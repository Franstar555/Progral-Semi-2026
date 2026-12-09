"use strict";

(function () {
    const raiz = document.documentElement;

    try {
        if (localStorage.getItem("comunidad-conecta-tema") === "dark") {
            raiz.dataset.theme = "dark";
        }
    } catch (error) {
        console.warn("No fue posible recuperar la preferencia del tema:", error);
    }

    // =========================================
    // SISTEMA GLOBAL DE MODALES
    // =========================================

    const SELECTOR_ENFOCABLE = [
        "a[href]",
        "button:not([disabled])",
        "input:not([disabled]):not([type='hidden'])",
        "select:not([disabled])",
        "textarea:not([disabled])",
        "[tabindex]:not([tabindex='-1'])",
        "[contenteditable='true']"
    ].join(",");

    const abiertos = [];
    const origenes = new WeakMap();
    const cierresSinFoco = new WeakSet();
    const configurados = new WeakSet();
    let ultimoDisparador = null;

    const observador = new MutationObserver(cambios => {
        cambios.forEach(cambio => {
            const dialogo = cambio.target;
            if (dialogo.open) alAbrir(dialogo);
            else alCerrar(dialogo);
        });
    });

    function esModal(dialogo) {
        try {
            return dialogo.matches(":modal");
        } catch (error) {
            return dialogo.open;
        }
    }

    function esApilable(dialogo) {
        return dialogo.hasAttribute("data-modal-apilable");
    }

    function esVisible(elemento) {
        return Boolean(elemento.offsetWidth || elemento.offsetHeight || elemento.getClientRects().length) &&
            getComputedStyle(elemento).visibility !== "hidden";
    }

    function elementosEnfocables(dialogo) {
        return [...dialogo.querySelectorAll(SELECTOR_ENFOCABLE)]
            .filter(elemento => !elemento.closest("[hidden], [inert]") && esVisible(elemento));
    }

    function selectorAlternativo(elemento) {
        if (elemento.id) return `#${CSS.escape(elemento.id)}`;

        const atributo = [...elemento.attributes].find(a => a.name.startsWith("data-") && a.value);
        if (!atributo) return null;

        const valor = atributo.value.replace(/["\\]/g, "\\$&");
        return `${elemento.tagName.toLowerCase()}[${atributo.name}="${valor}"]`;
    }

    function crearOrigen(elemento) {
        if (!elemento || elemento === document.body || !(elemento instanceof HTMLElement)) return null;
        return { elemento, selector: selectorAlternativo(elemento) };
    }

    function puedeRecibirFoco(elemento) {
        return elemento && elemento.isConnected && !elemento.disabled &&
            !elemento.closest("[inert], dialog:not([open])") && esVisible(elemento);
    }

    function enfocarOrigen(origen) {
        if (!origen) return;

        if (puedeRecibirFoco(origen.elemento)) {
            origen.elemento.focus({ preventScroll: true });
            return;
        }

        if (!origen.selector) return;

        const buscar = () => {
            const candidato = document.querySelector(origen.selector);
            if (!puedeRecibirFoco(candidato)) return false;
            if (document.activeElement && document.activeElement !== document.body) return true;
            candidato.focus({ preventScroll: true });
            return true;
        };

        if (buscar()) return;

        const espera = new MutationObserver(() => {
            if (buscar()) espera.disconnect();
        });

        espera.observe(document.body, { childList: true, subtree: true });
        setTimeout(() => espera.disconnect(), 2500);
    }

    function bloquearDesplazamiento() {
        if (raiz.classList.contains("cc-modal-abierto")) return;
        const ancho = Math.max(0, window.innerWidth - raiz.clientWidth);
        raiz.style.setProperty("--cc-compensacion-barra", `${ancho}px`);
        raiz.classList.add("cc-modal-abierto");
    }

    function liberarDesplazamiento() {
        raiz.classList.remove("cc-modal-abierto");
        raiz.style.removeProperty("--cc-compensacion-barra");
    }

    function asegurarEtiqueta(dialogo) {
        if (dialogo.hasAttribute("aria-labelledby") || dialogo.hasAttribute("aria-label")) return;

        const titulo = dialogo.querySelector("h1, h2, h3");
        if (!titulo) return;

        if (!titulo.id) titulo.id = `cc-titulo-${Math.random().toString(36).slice(2, 9)}`;
        dialogo.setAttribute("aria-labelledby", titulo.id);
    }

    function actualizarContadores(contenedor) {
        contenedor.querySelectorAll("[data-contador-de]").forEach(contador => {
            const campo = document.getElementById(contador.dataset.contadorDe);
            if (!campo) return;
            const maximo = Number(campo.getAttribute("maxlength")) || 0;
            const actual = campo.value.length;
            contador.textContent = maximo ? `${actual}/${maximo}` : String(actual);
            contador.classList.toggle("cc-contador-limite", maximo > 0 && actual >= maximo);
        });
    }

    function limpiarEstadosInvalidos(dialogo) {
        dialogo.querySelectorAll("[aria-invalid='true']").forEach(campo => campo.removeAttribute("aria-invalid"));
    }

    function cerrarOtros(dialogo) {
        if (esApilable(dialogo)) return;

        [...abiertos].forEach(otro => {
            if (otro === dialogo || esApilable(otro)) return;

            const propio = origenes.get(dialogo);
            if (!propio || (propio.elemento && otro.contains(propio.elemento))) {
                origenes.set(dialogo, origenes.get(otro) || null);
            }

            cierresSinFoco.add(otro);
            otro.close();
            alCerrar(otro);
        });
    }

    function alAbrir(dialogo) {
        if (abiertos.includes(dialogo) || !esModal(dialogo)) return;

        if (!origenes.has(dialogo)) {
            const candidato = ultimoDisparador && ultimoDisparador.isConnected && !dialogo.contains(ultimoDisparador)
                ? ultimoDisparador
                : null;
            origenes.set(dialogo, crearOrigen(candidato));
        }

        cerrarOtros(dialogo);
        abiertos.push(dialogo);
        bloquearDesplazamiento();
        asegurarEtiqueta(dialogo);
        dialogo.classList.remove("cc-modal-atencion");
        dialogo.scrollTop = 0;
        actualizarContadores(dialogo);

        if (!dialogo.contains(document.activeElement)) {
            const primero = elementosEnfocables(dialogo)[0];
            (primero || dialogo).focus({ preventScroll: true });
        }
    }

    function alCerrar(dialogo) {
        const indice = abiertos.indexOf(dialogo);
        if (indice === -1) return;

        abiertos.splice(indice, 1);
        if (!abiertos.length) liberarDesplazamiento();

        const origen = origenes.get(dialogo);
        origenes.delete(dialogo);
        limpiarEstadosInvalidos(dialogo);

        if (cierresSinFoco.has(dialogo)) {
            cierresSinFoco.delete(dialogo);
            return;
        }

        const enfoqueActual = document.activeElement;
        const enfoquePerdido = !enfoqueActual || enfoqueActual === document.body || dialogo.contains(enfoqueActual);

        if (enfoquePerdido || (origen && enfoqueActual !== origen.elemento)) {
            enfocarOrigen(origen);
        }
    }

    function clicFueraDelPanel(dialogo, evento) {
        const caja = dialogo.getBoundingClientRect();
        return evento.clientX < caja.left || evento.clientX > caja.right ||
            evento.clientY < caja.top || evento.clientY > caja.bottom;
    }

    function permiteCerrarFuera(dialogo) {
        const preferencia = dialogo.dataset.cerrarFuera;
        if (preferencia === "true") return true;
        if (preferencia === "false") return false;
        return !dialogo.querySelector("form");
    }

    function senalarModal(dialogo) {
        dialogo.classList.remove("cc-modal-atencion");
        void dialogo.offsetWidth;
        dialogo.classList.add("cc-modal-atencion");
        setTimeout(() => dialogo.classList.remove("cc-modal-atencion"), 400);
    }

    function configurar(dialogo) {
        if (!(dialogo instanceof HTMLDialogElement) || configurados.has(dialogo)) return;
        configurados.add(dialogo);

        let pulsacionFuera = false;

        dialogo.addEventListener("pointerdown", evento => {
            pulsacionFuera = evento.target === dialogo && clicFueraDelPanel(dialogo, evento);
        });

        dialogo.addEventListener("click", evento => {
            const fuera = pulsacionFuera && evento.target === dialogo && clicFueraDelPanel(dialogo, evento);
            pulsacionFuera = false;
            if (!fuera) return;

            if (permiteCerrarFuera(dialogo)) dialogo.close();
            else senalarModal(dialogo);
        });

        dialogo.addEventListener("close", () => alCerrar(dialogo));
        observador.observe(dialogo, { attributes: true, attributeFilter: ["open"] });
        asegurarEtiqueta(dialogo);

        if (dialogo.open) alAbrir(dialogo);
    }

    function abrir(dialogo, opciones = {}) {
        if (!(dialogo instanceof HTMLDialogElement)) return;
        configurar(dialogo);
        if (dialogo.open) return;

        const activo = opciones.origen ||
            (document.activeElement && document.activeElement !== document.body ? document.activeElement : ultimoDisparador);

        origenes.set(dialogo, crearOrigen(activo && !dialogo.contains(activo) ? activo : null));
        cerrarOtros(dialogo);
        dialogo.showModal();
        alAbrir(dialogo);
    }

    function cerrar(dialogo) {
        if (dialogo instanceof HTMLDialogElement && dialogo.open) dialogo.close();
    }

    // =========================================
    // VENTANA DE CONFIRMACIÓN
    // =========================================

    const ICONOS_CONFIRMACION = {
        peligro: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><path d="M3 6h18"/><path d="M8 6V4.5A1.5 1.5 0 0 1 9.5 3h5A1.5 1.5 0 0 1 16 4.5V6"/><path d="M18.5 6 17.6 19.2A2 2 0 0 1 15.6 21H8.4a2 2 0 0 1-2-1.8L5.5 6"/><path d="M10 11v5M14 11v5"/></svg>',
        info: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><circle cx="12" cy="12" r="9"/><path d="M12 11v5"/><path d="M12 7.5h.01"/></svg>'
    };

    let confirmacion = null;

    function crearConfirmacion() {
        const dialogo = document.createElement("dialog");
        dialogo.className = "cc-confirmacion";
        dialogo.setAttribute("role", "alertdialog");
        dialogo.setAttribute("aria-labelledby", "ccConfirmacionTitulo");
        dialogo.setAttribute("aria-describedby", "ccConfirmacionMensaje");
        dialogo.setAttribute("data-modal-apilable", "");
        dialogo.dataset.cerrarFuera = "true";

        const cuerpo = document.createElement("div");
        cuerpo.className = "cc-confirmacion-cuerpo";

        const icono = document.createElement("span");
        icono.className = "cc-confirmacion-icono";

        const textos = document.createElement("div");
        const titulo = document.createElement("h2");
        titulo.id = "ccConfirmacionTitulo";
        titulo.className = "cc-confirmacion-titulo";
        const mensaje = document.createElement("p");
        mensaje.id = "ccConfirmacionMensaje";
        mensaje.className = "cc-confirmacion-mensaje";
        textos.append(titulo, mensaje);
        cuerpo.append(icono, textos);

        const acciones = document.createElement("div");
        acciones.className = "cc-confirmacion-acciones";

        const cancelar = document.createElement("button");
        cancelar.type = "button";
        cancelar.className = "cc-btn cc-btn-secundario";
        cancelar.addEventListener("click", () => dialogo.close("cancelar"));

        const aceptar = document.createElement("button");
        aceptar.type = "button";
        aceptar.className = "cc-btn";
        aceptar.addEventListener("click", () => dialogo.close("confirmar"));

        acciones.append(cancelar, aceptar);
        dialogo.append(cuerpo, acciones);
        document.body.appendChild(dialogo);
        configurar(dialogo);

        return { dialogo, icono, titulo, mensaje, cancelar, aceptar };
    }

    function confirmar(opciones = {}) {
        const datos = typeof opciones === "string" ? { mensaje: opciones } : opciones;

        if (typeof HTMLDialogElement === "undefined" || !document.body) {
            return Promise.resolve(window.confirm([datos.titulo, datos.mensaje].filter(Boolean).join("\n\n")));
        }

        confirmacion = confirmacion || crearConfirmacion();
        const { dialogo, icono, titulo, mensaje, cancelar, aceptar } = confirmacion;

        if (dialogo.open) dialogo.close("cancelar");

        const tipo = datos.tipo === "info" ? "info" : "peligro";
        dialogo.dataset.tipo = tipo;
        icono.innerHTML = ICONOS_CONFIRMACION[tipo];
        titulo.textContent = datos.titulo || "Confirmar acción";
        mensaje.textContent = datos.mensaje || "";
        cancelar.textContent = datos.textoCancelar || "Cancelar";
        aceptar.textContent = datos.textoConfirmar || "Aceptar";
        aceptar.className = `cc-btn ${tipo === "peligro" ? "cc-btn-peligro" : "cc-btn-primario"}`;
        dialogo.returnValue = "";

        return new Promise(resolver => {
            dialogo.addEventListener("close", () => resolver(dialogo.returnValue === "confirmar"), { once: true });
            abrir(dialogo, { origen: datos.origen });
            (tipo === "peligro" ? cancelar : aceptar).focus();
        });
    }

    // =========================================
    // EVENTOS GLOBALES
    // =========================================

    function registrarDisparador(evento) {
        if (!(evento.target instanceof Element)) return;
        const elemento = evento.target.closest("button, a[href], [role='button'], input, select, textarea, [tabindex]");
        if (elemento) ultimoDisparador = elemento;
    }

    document.addEventListener("pointerdown", registrarDisparador, true);

    document.addEventListener("keydown", evento => {
        if (evento.key === "Enter" || evento.key === " ") registrarDisparador(evento);

        if (evento.key !== "Tab") return;

        const dialogo = abiertos[abiertos.length - 1];
        if (!dialogo || !dialogo.open) return;

        const lista = elementosEnfocables(dialogo);
        if (!lista.length) {
            evento.preventDefault();
            dialogo.focus();
            return;
        }

        const primero = lista[0];
        const ultimo = lista[lista.length - 1];
        const activo = document.activeElement;

        if (evento.shiftKey && (activo === primero || !dialogo.contains(activo))) {
            evento.preventDefault();
            ultimo.focus();
        } else if (!evento.shiftKey && (activo === ultimo || !dialogo.contains(activo))) {
            evento.preventDefault();
            primero.focus();
        }
    }, true);

    document.addEventListener("click", evento => {
        const boton = evento.target instanceof Element ? evento.target.closest("[data-cerrar-modal]") : null;
        if (boton) cerrar(boton.closest("dialog"));
    });

    document.addEventListener("input", evento => {
        const campo = evento.target;
        if (!(campo instanceof HTMLElement)) return;

        if (campo.getAttribute("aria-invalid") === "true") campo.removeAttribute("aria-invalid");

        if (campo.id) {
            document.querySelectorAll(`[data-contador-de="${CSS.escape(campo.id)}"]`).forEach(contador => {
                actualizarContadores(contador.parentElement || document);
            });
        }
    });

    document.addEventListener("change", evento => {
        const campo = evento.target;
        if (campo instanceof HTMLElement && campo.getAttribute("aria-invalid") === "true") {
            campo.removeAttribute("aria-invalid");
        }
    });

    // =========================================
    // BARRA LATERAL: POSICIÓN Y MENÚ MÓVIL
    // =========================================

    const CLAVE_LATERAL = "comunidad-conecta-lateral";

    function prepararBarraLateral() {
        const lateral = document.querySelector(".barra-lateral");
        if (!lateral) return;

        try {
            const guardado = Number(sessionStorage.getItem(CLAVE_LATERAL));
            if (guardado > 0) lateral.scrollTop = guardado;
        } catch (error) {
            console.warn("No fue posible recuperar la posición del menú:", error);
        }

        const activo = lateral.querySelector(".enlace-menu.activo");
        const desplazable = lateral.scrollHeight > lateral.clientHeight + 1;

        if (activo && desplazable) {
            const arriba = activo.offsetTop;
            const abajo = arriba + activo.offsetHeight;
            if (arriba < lateral.scrollTop || abajo > lateral.scrollTop + lateral.clientHeight) {
                lateral.scrollTop = Math.max(0, arriba - lateral.clientHeight / 3);
            }
        }

        const guardar = () => {
            try {
                sessionStorage.setItem(CLAVE_LATERAL, String(Math.round(lateral.scrollTop)));
            } catch (error) {
                console.warn("No fue posible guardar la posición del menú:", error);
            }
        };

        lateral.addEventListener("click", evento => {
            if (evento.target instanceof Element && evento.target.closest("a[href]")) guardar();
        });
        window.addEventListener("pagehide", guardar);

        const navegacion = lateral.querySelector(".navegacion");
        const marca = lateral.querySelector(".marca");
        if (!navegacion || !marca || lateral.querySelector(".cc-menu-alternar")) return;

        if (!navegacion.id) navegacion.id = "navegacionPrincipal";

        const alternar = document.createElement("button");
        alternar.type = "button";
        alternar.className = "cc-menu-alternar";
        alternar.setAttribute("aria-controls", navegacion.id);
        alternar.setAttribute("aria-expanded", "false");
        alternar.setAttribute("aria-label", "Menú de navegación");
        alternar.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true" focusable="false"><path d="M4 6h16M4 12h16M4 18h16"/></svg><span>Menú</span>';

        alternar.addEventListener("click", () => {
            const abierto = lateral.classList.toggle("cc-menu-abierto");
            alternar.setAttribute("aria-expanded", String(abierto));
        });

        document.addEventListener("keydown", evento => {
            if (evento.key === "Escape" && lateral.classList.contains("cc-menu-abierto") && !abiertos.length) {
                lateral.classList.remove("cc-menu-abierto");
                alternar.setAttribute("aria-expanded", "false");
                alternar.focus();
            }
        });

        marca.insertAdjacentElement("afterend", alternar);
        lateral.classList.add("cc-menu-movil");
    }

    // =========================================
    // INICIALIZACIÓN
    // =========================================

    function iniciar() {
        document.querySelectorAll("dialog").forEach(configurar);
        prepararBarraLateral();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", iniciar, { once: true });
    } else {
        iniciar();
    }

    window.Modales = Object.freeze({ abrir, cerrar, confirmar, configurar });
})();
