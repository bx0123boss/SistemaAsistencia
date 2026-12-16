(function () {
    let codeReader = null;
    let enviado = false;
    let videoElement = null;
    let dotNetReference = null;
    let camaras = [];
    let camaraIndex = 0;
    let currentTrack = null;
    let zoomCapabilities = null;
    let zoomActual = 1;
    let pinchStartDistance = 0;
    let pinchStartZoom = 1;
    let pinchAttachedVideo = null;
    let ultimoZoomAplicado = 0;
    let cambiandoCamara = false;

    function distancia(t1, t2) {
        const dx = t1.clientX - t2.clientX;
        const dy = t1.clientY - t2.clientY;
        return Math.sqrt(dx * dx + dy * dy);
    }

    function etiquetaCamara(camara) {
        return (camara && camara.label ? camara.label : '').toLowerCase();
    }

    function esCamaraTele(camara) {
        return /(tele|telephoto|periscope|x10|10x|ultra|macro|depth|mono|infrared|\bir\b)/.test(etiquetaCamara(camara));
    }

    function esCamaraPrincipal(camara) {
        return /(main|principal|wide|normal)/.test(etiquetaCamara(camara)) && !esCamaraTele(camara);
    }

    function indiceCamara(camara) {
        const coincidencia = etiquetaCamara(camara).match(/(?:camera2\s*|camera\s*)(\d+)/);
        return coincidencia ? parseInt(coincidencia[1], 10) : 999;
    }

    function ordenarCamaras(lista) {
        return lista
            .filter(function (camara) {
                return camara && camara.deviceId;
            })
            .sort(function (a, b) {
                const aTele = esCamaraTele(a) ? 1 : 0;
                const bTele = esCamaraTele(b) ? 1 : 0;
                if (aTele !== bTele) return aTele - bTele;

                const aPrincipal = esCamaraPrincipal(a) ? 0 : 1;
                const bPrincipal = esCamaraPrincipal(b) ? 0 : 1;
                if (aPrincipal !== bPrincipal) return aPrincipal - bPrincipal;

                const aIndice = indiceCamara(a);
                const bIndice = indiceCamara(b);
                if (aIndice !== bIndice) return aIndice - bIndice;

                return etiquetaCamara(a).localeCompare(etiquetaCamara(b));
            });
    }

    async function obtenerCamaras() {
        if (!navigator.mediaDevices || !navigator.mediaDevices.enumerateDevices) {
            return [];
        }

        let dispositivos = await navigator.mediaDevices.enumerateDevices();
        let videos = dispositivos.filter(function (d) {
            return d.kind === 'videoinput';
        });

        const faltanEtiquetas = videos.length === 0 || videos.some(function (v) {
            return !v.label;
        });

        if (faltanEtiquetas) {
            try {
                const stream = await navigator.mediaDevices.getUserMedia({
                    video: { facingMode: { ideal: 'environment' } }
                });
                stream.getTracks().forEach(function (track) {
                    track.stop();
                });
            } catch (error) {
                // Si el usuario niega el permiso, se intentará iniciar con facingMode.
            }

            dispositivos = await navigator.mediaDevices.enumerateDevices();
            videos = dispositivos.filter(function (d) {
                return d.kind === 'videoinput';
            });
        }

        if (!videos.length) {
            return [];
        }

        const traseras = [];
        const delanteras = [];
        const sinClasificar = [];

        for (const camara of videos) {
            const etiqueta = etiquetaCamara(camara);
            const esDelantera = /(front|user|frontal)/.test(etiqueta);
            const esTrasera = /(back|rear|environment|trasera)/.test(etiqueta);

            if (esDelantera && !esTrasera) {
                delanteras.push(camara);
            } else if (esTrasera) {
                traseras.push(camara);
            } else {
                sinClasificar.push(camara);
            }
        }

        if (traseras.length) {
            return ordenarCamaras(traseras);
        }

        if (sinClasificar.length) {
            return ordenarCamaras(sinClasificar.concat(delanteras));
        }

        return ordenarCamaras(delanteras);
    }

    function actualizarEtiquetaZoom() {
        const etiqueta = document.getElementById('movilZoomLabel');
        if (!etiqueta) return;

        if (zoomCapabilities) {
            etiqueta.textContent = zoomActual.toFixed(1) + 'x';
            etiqueta.style.display = 'block';
        } else {
            etiqueta.textContent = 'Zoom no disponible';
            etiqueta.style.display = 'block';
        }
    }

    function ocultarEtiquetaZoom() {
        const etiqueta = document.getElementById('movilZoomLabel');
        if (etiqueta) {
            etiqueta.style.display = 'none';
        }
    }

    async function aplicarZoom(valor, actualizarEtiqueta) {
        if (!currentTrack || !zoomCapabilities) {
            return false;
        }

        const { min, max, step } = zoomCapabilities;
        let zoom = Math.min(max, Math.max(min, valor));

        if (step > 0) {
            zoom = Math.round((zoom - min) / step) * step + min;
            zoom = Math.min(max, Math.max(min, zoom));
        }

        try {
            try {
                await currentTrack.applyConstraints({ advanced: [{ zoom: zoom }] });
            } catch (error) {
                await currentTrack.applyConstraints({ zoom: zoom });
            }

            zoomActual = zoom;
            if (actualizarEtiqueta !== false) {
                actualizarEtiquetaZoom();
            }
            return true;
        } catch (error) {
            return false;
        }
    }

    async function inicializarZoom(track) {
        currentTrack = track;
        zoomCapabilities = null;
        zoomActual = 1;

        if (!track || typeof track.getCapabilities !== 'function') {
            actualizarEtiquetaZoom();
            return;
        }

        const capacidades = track.getCapabilities();
        if (!capacidades || !capacidades.zoom) {
            actualizarEtiquetaZoom();
            return;
        }

        zoomCapabilities = {
            min: typeof capacidades.zoom.min === 'number' ? capacidades.zoom.min : 1,
            max: typeof capacidades.zoom.max === 'number' ? capacidades.zoom.max : 1,
            step: typeof capacidades.zoom.step === 'number' && capacidades.zoom.step > 0
                ? capacidades.zoom.step
                : 0.1
        };

        const configuracion = typeof track.getSettings === 'function' ? track.getSettings() : {};
        zoomActual = typeof configuracion.zoom === 'number'
            ? configuracion.zoom
            : zoomCapabilities.min;

        await aplicarZoom(zoomActual, true);
    }

    function onTouchStart(event) {
        if (event.touches.length !== 2) {
            pinchStartDistance = 0;
            return;
        }

        pinchStartDistance = distancia(event.touches[0], event.touches[1]);
        pinchStartZoom = zoomActual;
        ultimoZoomAplicado = 0;

        if (zoomCapabilities) {
            event.preventDefault();
        }
    }

    function onTouchMove(event) {
        if (event.touches.length !== 2 || !zoomCapabilities || pinchStartDistance <= 0) {
            return;
        }

        event.preventDefault();

        const ahora = Date.now();
        if (ahora - ultimoZoomAplicado < 50) {
            return;
        }
        ultimoZoomAplicado = ahora;

        const factor = distancia(event.touches[0], event.touches[1]) / pinchStartDistance;
        aplicarZoom(pinchStartZoom * factor, true);
    }

    function onTouchEnd(event) {
        if (event.touches.length < 2) {
            pinchStartDistance = 0;
        }
    }

    function asegurarGestosPinch(video) {
        if (pinchAttachedVideo === video) {
            return;
        }

        video.addEventListener('touchstart', onTouchStart, { passive: false });
        video.addEventListener('touchmove', onTouchMove, { passive: false });
        video.addEventListener('touchend', onTouchEnd, { passive: false });
        video.addEventListener('touchcancel', onTouchEnd, { passive: false });
        pinchAttachedVideo = video;
    }

    function liberarCamara() {
        if (codeReader) {
            try {
                codeReader.reset();
            } catch (error) {
                // Ignorar errores al liberar la cámara.
            }
            codeReader = null;
        }

        enviado = false;
        currentTrack = null;
        zoomCapabilities = null;
        pinchStartDistance = 0;
        ocultarEtiquetaZoom();
    }

    async function iniciarConCamara(deviceId) {
        if (!videoElement || !dotNetReference) {
            throw new Error('No se encontró el elemento de video para la cámara.');
        }

        liberarCamara();
        enviado = false;

        const constraints = {
            video: {
                width: { ideal: 1280 },
                height: { ideal: 720 }
            }
        };

        if (deviceId) {
            constraints.video.deviceId = { exact: deviceId };
        } else {
            constraints.video.facingMode = { ideal: 'environment' };
        }

        codeReader = new window.ZXing.BrowserMultiFormatReader();

        try {
            await codeReader.decodeFromConstraints(constraints, videoElement, function (result) {
                if (!result || enviado) {
                    return;
                }

                const text = (result.getText ? result.getText() : result.text || '').trim();
                if (!text) {
                    return;
                }

                enviado = true;
                dotNetReference.invokeMethodAsync('OnQrLeido', text).catch(function () {
                    // La vista puede haberse cerrado mientras se procesaba el QR.
                });
            });

            const track = codeReader.stream && typeof codeReader.stream.getVideoTracks === 'function'
                ? codeReader.stream.getVideoTracks()[0]
                : null;

            await inicializarZoom(track);
        } catch (error) {
            liberarCamara();
            throw error;
        }
    }

    async function iniciar(videoId, dotNetRef) {
        if (typeof window.ZXing === 'undefined') {
            throw new Error('No se cargó el lector QR. Recarga la página e inténtalo de nuevo.');
        }

        const video = document.getElementById(videoId);
        if (!video) {
            throw new Error('No se encontró el elemento de video para la cámara.');
        }

        videoElement = video;
        dotNetReference = dotNetRef;
        asegurarGestosPinch(video);

        camaras = await obtenerCamaras();
        camaraIndex = 0;

        await iniciarConCamara(camaras.length > 0 ? camaras[0].deviceId : null);
    }

    function detener() {
        liberarCamara();
        videoElement = null;
        dotNetReference = null;
    }

    async function cambiarCamara() {
        if (cambiandoCamara || camaras.length <= 1 || !videoElement || !dotNetReference) {
            return;
        }

        cambiandoCamara = true;
        try {
            camaraIndex = (camaraIndex + 1) % camaras.length;
            await iniciarConCamara(camaras[camaraIndex].deviceId);
        } finally {
            cambiandoCamara = false;
        }
    }

    window.movilEscaner = {
        iniciar: iniciar,
        detener: detener,
        cambiarCamara: cambiarCamara
    };
})();
