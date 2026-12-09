"use strict";

window.CiudadanoApi = (() => {
    async function request(url, options = {}) {
        const headers = {
            Accept: "application/json",
            ...(options.body && !(options.body instanceof FormData)
                ? { "Content-Type": "application/json" }
                : {}),
            ...(options.headers || {})
        };

        const response = await fetch(url, {
            ...options,
            headers,
            credentials: "same-origin",
            cache: "no-store"
        });

        const raw = await response.text();
        let data = null;
        if (raw) {
            try { data = JSON.parse(raw); }
            catch { data = { mensaje: raw }; }
        }

        if (!response.ok) {
            // Las respuestas de validación traen { mensaje, errores: { campo: [..] } }.
            const errores = data?.errores && typeof data.errores === "object"
                ? [...new Set(Object.values(data.errores).flat().filter(Boolean))]
                : [];
            throw new Error(
                (errores.length > 1 ? errores.join(" ") : null) ||
                data?.mensaje || errores[0] || data?.title || `Error HTTP ${response.status}`);
        }
        return data;
    }

    function escape(value) {
        return String(value ?? "").replace(/[&<>"']/g, ch => ({
            "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
        })[ch]);
    }

    function date(value) {
        if (!value) return "Sin fecha";
        const datePart = String(value).slice(0, 10);
        const parts = datePart.split("-");
        return parts.length === 3 ? `${parts[2]}/${parts[1]}/${parts[0]}` : datePart;
    }

    function message(element, text, isError = true) {
        if (!element) return;
        element.textContent = text || "";
        element.style.color = isError ? "#c0392b" : "#25834f";
    }

    function statusClass(value) {
        const text = String(value || "").toLocaleLowerCase("es");
        if (text.includes("cancel")) return "estado-cancelada";
        if (text.includes("final") || text.includes("resuelt") || text.includes("encontrad")) return "estado-disponible";
        if (text.includes("proceso") || text.includes("pendiente") || text.includes("programad")) return "estado-proceso";
        return "";
    }

    return { request, escape, date, message, statusClass };
})();
