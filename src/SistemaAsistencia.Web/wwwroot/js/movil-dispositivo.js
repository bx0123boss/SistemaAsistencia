(function () {
    const STORAGE_KEY = 'sa_checador_dispositivo_key';

    function bytesToHex(bytes) {
        let result = '';
        for (let i = 0; i < bytes.length; i++) {
            result += bytes[i].toString(16).padStart(2, '0');
        }
        return result;
    }

    function hexToBytes(hex) {
        if (!hex || hex.length % 2 !== 0) {
            throw new Error('La llave almacenada no tiene un formato válido.');
        }

        const bytes = new Uint8Array(hex.length / 2);
        for (let i = 0; i < bytes.length; i++) {
            bytes[i] = parseInt(hex.substring(i * 2, i * 2 + 2), 16);
        }
        return bytes;
    }

    async function sha256Hex(bytes) {
        if (!window.crypto || !window.crypto.subtle) {
            throw new Error('El navegador no permite generar la llave. Abre la página mediante HTTPS.');
        }

        const digest = await window.crypto.subtle.digest('SHA-256', bytes);
        return bytesToHex(new Uint8Array(digest));
    }

    async function generarYGuardarLlave() {
        if (!window.crypto || !window.crypto.getRandomValues) {
            throw new Error('El navegador no permite generar una llave criptográfica.');
        }

        const bytes = new Uint8Array(32);
        window.crypto.getRandomValues(bytes);

        const rawHex = bytesToHex(bytes);
        const hash = await sha256Hex(bytes);

        try {
            window.localStorage.setItem(STORAGE_KEY, rawHex);
        } catch (error) {
            throw new Error('No se pudo guardar la llave en este navegador.');
        }

        const nombre = (navigator.userAgent || 'Dispositivo móvil').substring(0, 150);
        return JSON.stringify({ hash: hash, nombre: nombre });
    }

    async function obtenerHashLlave() {
        let rawHex;
        try {
            rawHex = window.localStorage.getItem(STORAGE_KEY);
        } catch (error) {
            return null;
        }

        if (!rawHex || rawHex.length !== 64) {
            return null;
        }

        try {
            return await sha256Hex(hexToBytes(rawHex));
        } catch (error) {
            return null;
        }
    }

    function tieneLlave() {
        try {
            const rawHex = window.localStorage.getItem(STORAGE_KEY);
            return !!rawHex && rawHex.length === 64;
        } catch (error) {
            return false;
        }
    }

    window.movilDispositivo = {
        generarYGuardarLlave: generarYGuardarLlave,
        obtenerHashLlave: obtenerHashLlave,
        tieneLlave: tieneLlave
    };
})();
