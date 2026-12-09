"use strict";

const contenedor = document.getElementById("contenedorReportes");
const desdeInput = document.getElementById("desde");
const hastaInput = document.getElementById("hasta");
const estadoCarga = document.getElementById("estadoCarga");
const resumenIds = {
    usuarios: "kpiUsuarios",
    solicitudes: "kpiSolicitudes",
    donaciones: "kpiDonaciones",
    ayudas: "kpiAyudas"
};

// Tipos de columna: texto, numero, porcentaje, dias, fecha, ocupacion.
// Cada reporte declara su nivel, las tablas que consulta y la técnica SQL que usa
// el servidor (AnaliticaController), para que la complejidad sea verificable.
const definiciones = [
    {
        clave: "usuariosPorRol",
        titulo: "Usuarios por rol",
        descripcion: "Cuentas registradas en el período según su rol.",
        nivel: "Básico",
        tablas: "USUARIOS",
        tecnica: "GROUP BY + COUNT condicional",
        columnas: [
            ["etiqueta", "Rol", "texto"],
            ["total", "Usuarios", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["extra1", "Con departamento", "numero"]
        ]
    },
    {
        clave: "solicitudesPorEstado",
        titulo: "Solicitudes por estado",
        descripcion: "Volumen de solicitudes según su situación actual.",
        nivel: "Básico",
        tablas: "SOLICITUDES_AYUDA",
        tecnica: "GROUP BY + COUNT condicional",
        columnas: [
            ["etiqueta", "Estado", "texto"],
            ["total", "Solicitudes", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["extra1", "Prioridad alta", "numero"]
        ]
    },
    {
        clave: "solicitudesPorCategoria",
        titulo: "Solicitudes por categoría",
        descripcion: "Categorías con mayor demanda y su nivel de resolución.",
        nivel: "Intermedio",
        tablas: "SOLICITUDES_AYUDA ⋈ CATEGORIAS",
        tecnica: "JOIN + GROUP BY + conteos condicionales",
        columnas: [
            ["etiqueta", "Categoría", "texto"],
            ["total", "Solicitudes", "numero"],
            ["extra1", "Abiertas", "numero"],
            ["extra2", "Resueltas", "numero"],
            ["porcentaje2", "% resueltas", "porcentaje"]
        ]
    },
    {
        clave: "donacionesPorEstado",
        titulo: "Donaciones por estado",
        descripcion: "Disponibilidad de las donaciones y tiempo medio hasta la entrega.",
        nivel: "Intermedio",
        tablas: "DONACIONES",
        tecnica: "GROUP BY + AVG(DATEDIFF)",
        columnas: [
            ["etiqueta", "Estado", "texto"],
            ["total", "Donaciones", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["extra1", "Con beneficiario", "numero"],
            ["promedio", "Días hasta entrega", "dias"]
        ]
    },
    {
        clave: "mascotasPorEstado",
        titulo: "Reportes de mascotas por estado",
        descripcion: "Seguimiento de avisos de mascotas perdidas, encontradas o en adopción.",
        nivel: "Básico",
        tablas: "MASCOTAS",
        tecnica: "GROUP BY + COUNT condicional",
        columnas: [
            ["etiqueta", "Estado", "texto"],
            ["total", "Reportes", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["extra1", "Con fotografía", "numero"]
        ]
    },
    {
        clave: "solicitudesPorDepartamentoPrioridad",
        titulo: "Solicitudes por departamento y prioridad",
        descripcion: "Concentración geográfica de necesidades según su prioridad.",
        nivel: "Intermedio",
        tablas: "SOLICITUDES_AYUDA ⋈ DEPARTAMENTOS ⟕ UBICACIONES",
        tecnica: "JOIN + agrupación por dos columnas",
        columnas: [
            ["etiqueta", "Departamento", "texto"],
            ["secundaria", "Prioridad", "texto"],
            ["total", "Solicitudes", "numero"],
            ["extra1", "Abiertas", "numero"],
            ["porcentaje", "% del total", "porcentaje"]
        ]
    },
    {
        clave: "ofertasPorEstado",
        titulo: "Ofertas de ayuda por estado",
        descripcion: "Ofertas publicadas, su disponibilidad y variedad de categorías.",
        nivel: "Intermedio",
        tablas: "OFERTAS_AYUDA",
        tecnica: "GROUP BY + COUNT(DISTINCT)",
        columnas: [
            ["etiqueta", "Estado", "texto"],
            ["total", "Ofertas", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["extra1", "Categorías distintas", "numero"]
        ]
    },
    {
        clave: "ayudasPorEstado",
        titulo: "Ayudas por estado",
        descripcion: "Relaciones entre solicitudes y ofertas, personas que ayudan y territorios atendidos.",
        nivel: "Avanzado",
        tablas: "AYUDAS ⋈ SOLICITUDES_AYUDA ⋈ OFERTAS_AYUDA ⋈ DEPARTAMENTOS",
        tecnica: "JOIN de 4 tablas + COUNT(DISTINCT)",
        columnas: [
            ["etiqueta", "Estado", "texto"],
            ["total", "Ayudas", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["extra1", "Solicitudes", "numero"],
            ["extra2", "Oferentes", "numero"],
            ["extra3", "Departamentos", "numero"]
        ]
    },
    {
        clave: "reportesPorCategoriaEstado",
        titulo: "Reportes comunitarios por categoría y estado",
        descripcion: "Situaciones comunitarias por tipo, avance y tiempo medio de resolución.",
        nivel: "Avanzado",
        tablas: "REPORTES_COMUNITARIOS ⋈ CATEGORIAS",
        tecnica: "JOIN + agrupación doble + AVG(DATEDIFF)",
        columnas: [
            ["etiqueta", "Categoría", "texto"],
            ["secundaria", "Estado", "texto"],
            ["total", "Reportes", "numero"],
            ["porcentaje", "% del total", "porcentaje"],
            ["promedio", "Días de resolución", "dias"]
        ]
    },
    {
        clave: "actividadesOcupacion",
        titulo: "Participación y ocupación de actividades",
        descripcion: "Cupos, inscripciones activas y asistencia de cada actividad del período.",
        nivel: "Avanzado",
        tablas: "ACTIVIDADES ⋈ PARTICIPANTES_ACTIVIDAD ⟕ UBICACIONES",
        tecnica: "Subconsultas correlacionadas + porcentaje de ocupación",
        ancho: true,
        columnas: [
            ["actividad", "Actividad", "texto"],
            ["fecha", "Fecha", "fecha"],
            ["estado", "Estado", "texto"],
            ["departamento", "Departamento", "texto"],
            ["cupos", "Cupos", "numero"],
            ["inscritos", "Inscritos", "numero"],
            ["asistencias", "Asistencias", "numero"],
            ["disponibles", "Disponibles", "numero"],
            ["ocupacion", "Ocupación", "ocupacion"]
        ]
    }
];

let datosActuales = null;

function escapar(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, caracter => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#039;" })[caracter]);
}

function numero(valor, decimales = 0) {
    return new Intl.NumberFormat("es-SV", {
        minimumFractionDigits: decimales,
        maximumFractionDigits: decimales
    }).format(Number(valor || 0));
}

function fechaTexto(valor) {
    if (!valor) return "—";
    const texto = String(valor).substring(0, 10);
    const partes = texto.split("-");
    return partes.length === 3 ? `${partes[2]}/${partes[1]}/${partes[0]}` : texto;
}

function claseNivel(nivel) {
    return {
        "Básico": "ra-nivel-basico",
        "Intermedio": "ra-nivel-intermedio",
        "Avanzado": "ra-nivel-avanzado"
    }[nivel] || "ra-nivel-basico";
}

function textoCelda(fila, clave, tipo) {
    const valor = fila[clave];

    switch (tipo) {
        case "numero":
            return valor === null || valor === undefined ? "—" : numero(valor);
        case "porcentaje":
        case "ocupacion":
            return valor === null || valor === undefined ? "—" : `${numero(valor, 1)} %`;
        case "dias":
            return valor === null || valor === undefined ? "—" : `${numero(valor, 1)} días`;
        case "fecha":
            return fechaTexto(valor);
        default:
            return valor === null || valor === undefined || valor === "" ? "—" : String(valor);
    }
}

function celda(fila, [clave, , tipo]) {
    if (tipo === "ocupacion") {
        const porcentaje = Math.max(0, Math.min(100, Number(fila[clave] || 0)));
        return `<td class="ra-num"><div class="ra-ocupacion"><progress max="100" value="${porcentaje}" aria-label="${numero(porcentaje, 1)} % de ocupación"></progress><span>${escapar(textoCelda(fila, clave, tipo))}</span></div></td>`;
    }

    const clase = tipo === "texto" || tipo === "fecha" ? "" : ' class="ra-num"';
    return `<td${clase}>${escapar(textoCelda(fila, clave, tipo))}</td>`;
}

function etiquetaBarra(fila) {
    return fila.secundaria ? `${fila.etiqueta} · ${fila.secundaria}` : (fila.etiqueta ?? "Registro");
}

function dibujarBarras(definicion, filas) {
    if (definicion.ancho || filas.length === 0) return "";

    const maximo = Math.max(1, ...filas.map(fila => Number(fila.total || 0)));

    return `<div class="ra-barras" aria-hidden="true">${filas.map(fila => {
        const valor = Number(fila.total || 0);
        const ancho = Math.max(valor > 0 ? 2 : 0, Math.round(valor / maximo * 100));
        return `<div class="ra-barra"><span>${escapar(etiquetaBarra(fila))}</span><div class="ra-barra-fondo"><div class="ra-barra-valor" style="width:${ancho}%"></div></div><span class="ra-barra-numero">${numero(valor)}</span></div>`;
    }).join("")}</div>`;
}

function dibujarReporte(definicion, filas, indice) {
    const encabezados = definicion.columnas
        .map(([, titulo, tipo]) => `<th scope="col"${tipo === "texto" || tipo === "fecha" ? "" : ' class="ra-num"'}>${escapar(titulo)}</th>`)
        .join("");

    const cuerpo = filas.length
        ? filas.map(fila => `<tr>${definicion.columnas.map(columna => celda(fila, columna)).join("")}</tr>`).join("")
        : `<tr><td colspan="${definicion.columnas.length}" class="ra-vacio">No hay registros para el período seleccionado.</td></tr>`;

    const plural = (cantidad, singular, plural) => `${numero(cantidad)} ${cantidad === 1 ? singular : plural}`;
    const sumaTotal = filas.reduce((suma, fila) => suma + Number(fila.total || 0), 0);
    const totalRegistros = definicion.clave === "actividadesOcupacion"
        ? plural(filas.length, "actividad", "actividades")
        : `${plural(sumaTotal, "registro", "registros")} · ${plural(filas.length, "grupo", "grupos")}`;

    return `<article class="ra-card${definicion.ancho ? " ra-card-ancha ra-card-ocupacion" : ""}" id="reporte-${indice}">
        <div class="ra-card-cabecera">
            <div>
                <span class="ra-nivel ${claseNivel(definicion.nivel)}">${escapar(definicion.nivel)}</span>
                <h3>${indice}. ${escapar(definicion.titulo)}</h3>
                <p>${escapar(definicion.descripcion)}</p>
            </div>
            <div class="ra-acciones">
                <span class="ra-numero">${totalRegistros}</span>
                <button class="ra-exportar" type="button" data-exportar="${definicion.clave}"${filas.length ? "" : " disabled"}>Exportar CSV</button>
            </div>
        </div>
        <div class="ra-tabla-wrap"><table class="ra-tabla"><thead><tr>${encabezados}</tr></thead><tbody>${cuerpo}</tbody></table></div>
        ${dibujarBarras(definicion, filas)}
        <p class="ra-nota"><strong>Tablas:</strong> ${escapar(definicion.tablas)} · <strong>Técnica:</strong> ${escapar(definicion.tecnica)}</p>
    </article>`;
}

function textoPeriodo() {
    const desde = desdeInput.value ? fechaTexto(desdeInput.value) : "el inicio";
    const hasta = hastaInput.value ? fechaTexto(hastaInput.value) : "hoy";
    return `Período: desde ${desde} hasta ${hasta}`;
}

async function cargarReportes() {
    const desde = desdeInput.value;
    const hasta = hastaInput.value;
    estadoCarga.classList.remove("ra-error-texto");

    if (desde && hasta && desde > hasta) {
        estadoCarga.textContent = "La fecha inicial no puede superar la fecha final.";
        estadoCarga.classList.add("ra-error-texto");
        return;
    }

    estadoCarga.textContent = "Consultando SQL Server...";
    contenedor.innerHTML = `<div class="ra-cargando">Consultando los diez reportes...</div>`;

    const parametros = new URLSearchParams();
    if (desde) parametros.set("desde", desde);
    if (hasta) parametros.set("hasta", hasta);

    try {
        const respuesta = await fetch(`/api/analitica/reportes?${parametros.toString()}`, {
            credentials: "same-origin",
            cache: "no-store",
            headers: { Accept: "application/json" }
        });
        const tipo = respuesta.headers.get("content-type") || "";
        const resultado = tipo.includes("application/json") ? await respuesta.json() : await respuesta.text();
        if (!respuesta.ok) {
            const mensaje = resultado && typeof resultado === "object" ? resultado.mensaje || resultado.title : resultado;
            throw new Error(mensaje || `No se pudieron consultar los reportes (${respuesta.status}).`);
        }

        datosActuales = resultado;
        const resumen = resultado.resumen || {};
        document.getElementById(resumenIds.usuarios).textContent = numero(resumen.usuarios);
        document.getElementById(resumenIds.solicitudes).textContent = numero(resumen.solicitudes);
        document.getElementById(resumenIds.donaciones).textContent = numero(resumen.donaciones);
        document.getElementById(resumenIds.ayudas).textContent = numero(resumen.ayudas);

        const datasets = resultado.reportes || {};
        contenedor.innerHTML = definiciones
            .map((definicion, index) => dibujarReporte(definicion, datasets[definicion.clave] || [], index + 1))
            .join("");

        const generado = resultado.generadoEn ? new Date(resultado.generadoEn).toLocaleString("es-SV") : new Date().toLocaleString("es-SV");
        estadoCarga.textContent = `${textoPeriodo()} · Actualizado ${generado}`;
    } catch (error) {
        datosActuales = null;
        contenedor.innerHTML = `<div class="ra-error">${escapar(error.message)}</div>`;
        estadoCarga.textContent = "No fue posible actualizar los reportes.";
        estadoCarga.classList.add("ra-error-texto");
    }
}

// Evita que una celda se interprete como fórmula al abrir el CSV en una hoja de cálculo.
function protegerCeldaCsv(valor) {
    const texto = String(valor ?? "");
    return /^[\s]*[=+@-]/.test(texto) ? `'${texto}` : texto;
}

function valorCsv(fila, [clave, , tipo]) {
    const valor = fila[clave];
    if (valor === null || valor === undefined) return "";
    if (tipo === "fecha") return fechaTexto(valor);
    if (tipo === "texto") return protegerCeldaCsv(valor);
    return String(valor);
}

function exportarCsv(clave) {
    if (!datosActuales) return;
    const definicion = definiciones.find(x => x.clave === clave);
    if (!definicion) return;
    const filas = (datosActuales.reportes || {})[clave] || [];
    if (filas.length === 0) return;

    const contenido = [
        definicion.columnas.map(columna => columna[1]),
        ...filas.map(fila => definicion.columnas.map(columna => valorCsv(fila, columna)))
    ];
    const csv = contenido
        .map(fila => fila.map(valor => `"${String(valor ?? "").replace(/"/g, '""')}"`).join(","))
        .join("\r\n");
    const blob = new Blob(["﻿" + csv], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const enlace = document.createElement("a");
    const sufijo = [desdeInput.value, hastaInput.value].filter(Boolean).join("_a_");
    enlace.href = url;
    enlace.download = `${clave}${sufijo ? `_${sufijo}` : ""}.csv`;
    document.body.appendChild(enlace);
    enlace.click();
    enlace.remove();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}

function fechaIso(fecha) {
    return `${fecha.getFullYear()}-${String(fecha.getMonth() + 1).padStart(2, "0")}-${String(fecha.getDate()).padStart(2, "0")}`;
}

function aplicarUltimosDoceMeses() {
    const hasta = new Date();
    const desde = new Date();
    desde.setMonth(desde.getMonth() - 12);
    desdeInput.value = fechaIso(desde);
    hastaInput.value = fechaIso(hasta);
}

contenedor.addEventListener("click", event => {
    const boton = event.target.closest("[data-exportar]");
    if (boton && !boton.disabled) exportarCsv(boton.dataset.exportar);
});
document.getElementById("btnAplicar").addEventListener("click", cargarReportes);
document.getElementById("btnLimpiar").addEventListener("click", () => {
    aplicarUltimosDoceMeses();
    cargarReportes();
});
document.getElementById("btnImprimir").addEventListener("click", () => window.print());

aplicarUltimosDoceMeses();
cargarReportes();
