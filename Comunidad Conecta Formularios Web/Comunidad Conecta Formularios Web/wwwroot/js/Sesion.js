"use strict";

// ============================================
// CONFIGURACIÓN DEL TEMA
// ============================================

const CLAVE_TEMA = "comunidad-conecta-tema";

function obtenerTemaGuardado() {
    try {
        return localStorage.getItem(CLAVE_TEMA) === "dark" ? "dark" : "light";
    } catch (error) {
        console.warn("No fue posible recuperar la preferencia del tema:", error);
        return "light";
    }
}

function guardarTema(tema) {
    try {
        localStorage.setItem(CLAVE_TEMA, tema);
    } catch (error) {
        console.warn("No fue posible guardar la preferencia del tema:", error);
    }
}

function aplicarTema(tema, guardar = false) {
    const temaValido = tema === "dark" ? "dark" : "light";
    document.documentElement.dataset.theme = temaValido;

    if (guardar) {
        guardarTema(temaValido);
    }

    actualizarBotonTema();
}

function cargarEstilosTema() {
    if (document.getElementById("estilosTemaGlobal")) return;

    const enlace = document.createElement("link");
    enlace.id = "estilosTemaGlobal";
    enlace.rel = "stylesheet";
    enlace.href = "/css/tema.css";
    document.head.appendChild(enlace);
}

const ICONO_LUNA = `
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"
         stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
        <path d="M20.2 15.2A8.7 8.7 0 0 1 8.8 3.8 8.8 8.8 0 1 0 20.2 15.2Z"/>
    </svg>
`;

const ICONO_SOL = `
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"
         stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
        <circle cx="12" cy="12" r="4"/>
        <path d="M12 2v2"/><path d="M12 20v2"/>
        <path d="m4.93 4.93 1.42 1.42"/><path d="m17.65 17.65 1.42 1.42"/>
        <path d="M2 12h2"/><path d="M20 12h2"/>
        <path d="m4.93 19.07 1.42-1.42"/><path d="m17.65 6.35 1.42-1.42"/>
    </svg>
`;

function actualizarBotonTema() {
    const boton = document.getElementById("btnTema");
    if (!boton) return;

    const estaOscuro = document.documentElement.dataset.theme === "dark";

    boton.innerHTML = estaOscuro ? ICONO_SOL : ICONO_LUNA;
    boton.title = estaOscuro ? "Cambiar a modo claro" : "Cambiar a modo oscuro";
    boton.setAttribute("aria-label", estaOscuro ? "Activar modo claro" : "Activar modo oscuro");
    boton.setAttribute("aria-pressed", estaOscuro ? "true" : "false");
}

function crearBotonTema() {
    const encabezado = document.querySelector(".barra-superior");
    if (!encabezado || document.getElementById("btnTema")) return;

    const boton = document.createElement("button");
    boton.type = "button";
    boton.id = "btnTema";
    boton.className = "btn-tema";

    boton.addEventListener("click", () => {
        const temaActual = document.documentElement.dataset.theme;
        aplicarTema(temaActual === "dark" ? "light" : "dark", true);
    });

    const perfil = encabezado.querySelector(".perfil");

    if (perfil) {
        encabezado.insertBefore(boton, perfil);
    } else {
        encabezado.appendChild(boton);
    }

    actualizarBotonTema();
}

aplicarTema(obtenerTemaGuardado());
cargarEstilosTema();
crearBotonTema();

// ============================================
// CIERRE DE SESIÓN
// ============================================

const btnCerrarSesion = document.getElementById("btnCerrarSesion");

if (btnCerrarSesion) {
    btnCerrarSesion.addEventListener("click", async evento => {
        evento.preventDefault();

        try {
            btnCerrarSesion.style.pointerEvents = "none";
            btnCerrarSesion.style.opacity = "0.7";

            const respuesta = await fetch("/api/auth/logout", {
                method: "POST",
                credentials: "same-origin"
            });

            if (!respuesta.ok) {
                throw new Error("No se pudo cerrar la sesión.");
            }

            window.location.replace("/");
        } catch (error) {
            btnCerrarSesion.style.pointerEvents = "";
            btnCerrarSesion.style.opacity = "";
            alert(error.message || "Ocurrió un error al cerrar la sesión.");
        }
    });
}

// ============================================
// AVATAR
// ============================================

function esFotoPerfilLocal(ruta) {
    return /^\/uploads\/perfiles\/[A-Za-z0-9_-]+\.(jpg|jpeg|png|webp)$/i.test(String(ruta || "").trim());
}

function actualizarAvatarComunidad(foto, nombres, apellidos) {
    const iniciales = (
        `${(nombres || "").trim().charAt(0)}${(apellidos || "").trim().charAt(0)}`
    ).toUpperCase() || "CC";

    const ruta = String(foto || "").trim();
    const fotoPermitida = esFotoPerfilLocal(ruta);

    document.querySelectorAll(".barra-superior .avatar").forEach(avatar => {
        if (!fotoPermitida) {
            avatar.replaceChildren(document.createTextNode(iniciales));
            avatar.removeAttribute("aria-label");
            return;
        }

        const imagen = document.createElement("img");
        imagen.src = ruta;
        imagen.alt = `Fotografía de ${nombres || "usuario"}`;
        imagen.loading = "lazy";

        imagen.addEventListener("error", () => {
            avatar.replaceChildren(document.createTextNode(iniciales));
            avatar.removeAttribute("aria-label");
        });

        avatar.replaceChildren(imagen);
        avatar.setAttribute("aria-label", `Fotografía de ${nombres || "usuario"} ${apellidos || ""}`.trim());
    });
}

window.actualizarAvatarComunidad = actualizarAvatarComunidad;

// ============================================
// NAVEGACIÓN SEGÚN EL ROL
// ============================================

const MENU_ADMINISTRADOR = [
    { icono: "⌂", nombre: "Inicio", ruta: "/paginas/inicio.html" },
    { seccion: "GESTIÓN" },
    { icono: "▤", nombre: "Solicitudes", ruta: "/paginas/solicitudes.html" },
    { icono: "✚", nombre: "Ofertas y ayudas", ruta: "/paginas/ofrecer-ayuda.html" },
    { icono: "♡", nombre: "Donaciones", ruta: "/paginas/donaciones.html" },
    { icono: "▣", nombre: "Reportes comunitarios", ruta: "/paginas/reportes.html" },
    { icono: "▦", nombre: "Actividades", ruta: "/paginas/actividades.html" },
    { icono: "♧", nombre: "Mascotas", ruta: "/paginas/mascotas.html" },
    { seccion: "CATÁLOGOS" },
    { icono: "▧", nombre: "Categorías", ruta: "/paginas/categorias.html" },
    { icono: "✦", nombre: "Habilidades", ruta: "/paginas/habilidades.html" },
    { icono: "◎", nombre: "Ubicaciones", ruta: "/paginas/ubicaciones.html" },
    { icono: "♙", nombre: "Usuarios", ruta: "/paginas/usuarios.html" },
    { seccion: "ANÁLISIS" },
    { icono: "▥", nombre: "Centro de reportes", ruta: "/paginas/reportes-analiticos.html" },
    { icono: "◉", nombre: "Mi perfil", ruta: "/paginas/perfil.html" }
];

const MENU_CIUDADANO = [
    { icono: "⌂", nombre: "Inicio", ruta: "/paginas/inicio-ciudadano.html" },
    { icono: "✦", nombre: "Para mí", ruta: "/paginas/oportunidades.html" },
    { icono: "▤", nombre: "Solicitar ayuda", ruta: "/paginas/solicitar-ayuda.html" },
    { icono: "✚", nombre: "Ofrecer ayuda", ruta: "/paginas/ofrecer-ayuda-ciudadano.html" },
    { icono: "♡", nombre: "Donaciones", ruta: "/paginas/donaciones-ciudadano.html" },
    { icono: "⚑", nombre: "Reportar problema", ruta: "/paginas/reportes-ciudadano.html" },
    { icono: "♧", nombre: "Mascotas", ruta: "/paginas/mascotas-ciudadano.html" },
    { icono: "▦", nombre: "Actividades", ruta: "/paginas/actividades-ciudadano.html" },
    { icono: "◉", nombre: "Mi perfil", ruta: "/paginas/perfil.html" }
];

function configurarNavegacionPorRol(rol) {
    const navegacion = document.querySelector(".barra-lateral .navegacion");
    if (!navegacion) return;

    const esCiudadano = String(rol || "").trim().toLowerCase() === "ciudadano";
    const menu = esCiudadano ? MENU_CIUDADANO : MENU_ADMINISTRADOR;
    const inicio = esCiudadano ? "/paginas/inicio-ciudadano.html" : "/paginas/inicio.html";

    const marca = document.querySelector(".barra-lateral .marca");
    if (marca) marca.href = inicio;

    const tituloMenu = document.querySelector(".barra-lateral .menu-titulo");
    if (tituloMenu) tituloMenu.textContent = esCiudadano ? "MI ESPACIO" : "MENÚ PRINCIPAL";

    const rutaActual = window.location.pathname.toLowerCase();
    const fragmento = document.createDocumentFragment();

    menu.forEach(entrada => {
        if (entrada.seccion) {
            const seccion = document.createElement("p");
            seccion.className = "menu-seccion";
            seccion.textContent = entrada.seccion;
            fragmento.appendChild(seccion);
            return;
        }

        const enlace = document.createElement("a");
        enlace.href = entrada.ruta;
        enlace.className = "enlace-menu";

        const icono = document.createElement("span");
        icono.textContent = entrada.icono;
        icono.setAttribute("aria-hidden", "true");

        enlace.appendChild(icono);
        enlace.appendChild(document.createTextNode(` ${entrada.nombre}`));

        if (rutaActual === entrada.ruta.toLowerCase()) {
            enlace.classList.add("activo");
            enlace.setAttribute("aria-current", "page");
        }

        fragmento.appendChild(enlace);
    });

    navegacion.replaceChildren(fragmento);
}

window.configurarNavegacionPorRol = configurarNavegacionPorRol;

// ============================================
// AVISOS DE ACCESO
// ============================================

function mostrarAvisoAcceso() {
    const parametros = new URLSearchParams(window.location.search);
    if (parametros.get("acceso") !== "denegado") return;

    const contenedor = document.querySelector(".zona-principal .contenido-inicio, .zona-principal .cm-contenido, .zona-principal");
    if (!contenedor) return;

    const aviso = document.createElement("div");
    aviso.className = "aviso-acceso";
    aviso.setAttribute("role", "alert");
    aviso.textContent = "No tienes permiso para abrir esa página con tu rol actual. Te trajimos a tu inicio.";

    const cerrar = document.createElement("button");
    cerrar.type = "button";
    cerrar.textContent = "×";
    cerrar.setAttribute("aria-label", "Cerrar aviso");
    cerrar.addEventListener("click", () => aviso.remove());
    aviso.appendChild(cerrar);

    contenedor.prepend(aviso);

    parametros.delete("acceso");
    const consulta = parametros.toString();
    window.history.replaceState(null, "", window.location.pathname + (consulta ? `?${consulta}` : ""));
}

mostrarAvisoAcceso();

// ============================================
// SINCRONIZAR PERFIL, MENÚ Y AVATAR
// ============================================

async function sincronizarSesion() {
    const necesitaPerfil =
        document.querySelector(".barra-superior .avatar") ||
        document.querySelector(".barra-lateral .navegacion");

    if (!necesitaPerfil) return;

    try {
        const respuesta = await fetch("/api/perfil", {
            method: "GET",
            credentials: "same-origin",
            cache: "no-store",
            headers: { Accept: "application/json" }
        });

        if (respuesta.status === 401) {
            window.location.replace("/?sesion=expirada");
            return;
        }

        if (!respuesta.ok) return;

        const resultado = await respuesta.json();
        if (!resultado.perfil) return;

        configurarNavegacionPorRol(resultado.perfil.rol ?? resultado.perfil.Rol);
        actualizarAvatarComunidad(resultado.perfil.foto, resultado.perfil.nombres, resultado.perfil.apellidos);
    } catch (error) {
        console.error("No fue posible sincronizar la sesión:", error);
    }
}

sincronizarSesion();
