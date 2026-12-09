"use strict";

// ============================================
// INDICADORES DEL PANEL DE ADMINISTRACIÓN
// ============================================

// Los totales se calculan en SQL Server con COUNT (GET /api/analitica/resumen)
// en lugar de descargar colecciones completas para contarlas en el navegador.
const API_RESUMEN = "/api/analitica/resumen";

const formatoNumero = new Intl.NumberFormat("es-SV");

const indicadores = [
    {
        nombre: "Donaciones",
        elementoValor: "totalDonaciones",
        elementoEstado: "estadoDonaciones",
        valor: datos => datos.donaciones,
        detalle: datos => `${formatoNumero.format(datos.donacionesDisponibles ?? 0)} disponibles para asignar`
    },
    {
        nombre: "Solicitudes",
        elementoValor: "totalSolicitudes",
        elementoEstado: "estadoSolicitudes",
        valor: datos => datos.solicitudes,
        detalle: datos => `${formatoNumero.format(datos.solicitudesAbiertas ?? 0)} abiertas · ${formatoNumero.format(datos.ayudasEnProceso ?? 0)} ayudas en proceso`
    },
    {
        nombre: "Reportes de mascotas",
        elementoValor: "totalMascotas",
        elementoEstado: "estadoMascotas",
        valor: datos => datos.mascotas,
        detalle: () => "Reportes registrados"
    },
    {
        nombre: "Usuarios",
        elementoValor: "totalUsuarios",
        elementoEstado: "estadoUsuarios",
        valor: datos => datos.usuarios,
        detalle: datos => `Cuentas registradas · ${formatoNumero.format(datos.reportesPendientes ?? 0)} reportes comunitarios por atender`
    }
];

// ============================================
// CONSULTAR EL RESUMEN
// ============================================

async function consultarResumen() {

    const respuesta = await fetch(API_RESUMEN, {
        method: "GET",
        credentials: "same-origin",
        cache: "no-store",
        headers: {
            Accept: "application/json"
        }
    });

    const contenido = await respuesta.text();

    let datos = null;

    if (contenido) {

        try {

            datos = JSON.parse(contenido);

        } catch {

            throw new Error(
                "El servidor no devolvió una respuesta JSON válida."
            );
        }
    }

    if (!respuesta.ok) {

        throw new Error(
            datos?.mensaje ||
            datos?.title ||
            `Error HTTP ${respuesta.status}`
        );
    }

    if (!datos || typeof datos !== "object") {

        throw new Error(
            "La API no devolvió el resumen esperado."
        );
    }

    return datos;
}

// ============================================
// PINTAR LOS INDICADORES
// ============================================

function obtenerElementos(indicador) {

    const elementoValor = document.getElementById(indicador.elementoValor);
    const elementoEstado = document.getElementById(indicador.elementoEstado);

    if (!elementoValor || !elementoEstado) {

        console.error(
            `No se encontraron los elementos HTML de ${indicador.nombre}.`
        );

        return null;
    }

    return { elementoValor, elementoEstado };
}

function mostrarCargando() {

    indicadores.forEach(indicador => {

        const elementos = obtenerElementos(indicador);

        if (elementos) {
            elementos.elementoEstado.textContent = "Consultando registros...";
        }
    });
}

function mostrarResumen(datos) {

    indicadores.forEach(indicador => {

        const elementos = obtenerElementos(indicador);

        if (!elementos) return;

        const valor = Number(indicador.valor(datos));

        elementos.elementoValor.textContent = Number.isFinite(valor)
            ? formatoNumero.format(valor)
            : "—";

        elementos.elementoEstado.textContent = indicador.detalle(datos);
        elementos.elementoValor.removeAttribute("title");
    });
}

function mostrarError(error) {

    indicadores.forEach(indicador => {

        const elementos = obtenerElementos(indicador);

        if (!elementos) return;

        elementos.elementoValor.textContent = "—";
        elementos.elementoEstado.textContent = "No disponible";
        elementos.elementoValor.title = error.message;
    });

    console.error("Error al cargar el resumen general:", error);
}

async function cargarResumenGeneral() {

    mostrarCargando();

    try {

        mostrarResumen(await consultarResumen());

    } catch (error) {

        mostrarError(error);
    }
}

// ============================================
// INICIALIZACIÓN
// ============================================

function inicializarDashboard() {

    if (!document.querySelector(".estadisticas")) {
        return;
    }

    cargarResumenGeneral();
}

if (document.readyState === "loading") {

    document.addEventListener(
        "DOMContentLoaded",
        inicializarDashboard
    );

} else {

    inicializarDashboard();
}
