"use strict";

const API = {
    donaciones: "/api/donaciones",
    categorias: "/api/categorias?estado=true",
    donantes: "/api/usuarios/donantes",
    beneficiarios: "/api/donaciones/beneficiarios",
    puntosEntrega: "/api/donaciones/puntos-entrega"
};

const tabla = document.getElementById("tablaDonaciones");
const buscar = document.getElementById("buscarDonacion");
const filtroEstado = document.getElementById("filtroEstado");
const modal = document.getElementById("modalDonacion");
const modalDetalles = document.getElementById("modalDetalles");
const modalAsignar = document.getElementById("modalAsignar");
const formulario = document.getElementById("formDonacion");
const formularioAsignar = document.getElementById("formAsignar");
const mensaje = document.getElementById("mensajeDonacion");
const selectCategoria = document.getElementById("categoriaDonacion");
const selectDonante = document.getElementById("donante");
const selectBeneficiario = document.getElementById("beneficiarioDonacion");
const selectPuntoEntrega = document.getElementById("puntoEntregaDonacion");

let donaciones = [];
let categorias = [];
let donantes = [];
let beneficiarios = [];
let puntosEntrega = [];

const obtenerFechaLocal = () => {
    const fecha = new Date();
    const zona = fecha.getTimezoneOffset() * 60000;
    return new Date(fecha.getTime() - zona).toISOString().slice(0, 10);
};

function escapar(texto) {
    return String(texto ?? "").replace(/[&<>"']/g, caracter => ({
        "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
    })[caracter]);
}

function formatoFecha(fecha) {
    if (!fecha) return "Sin fecha";
    const partes = String(fecha).slice(0, 10).split("-");
    return partes.length === 3 ? `${partes[2]}/${partes[1]}/${partes[0]}` : "Sin fecha";
}

function esEstado(actual, esperado) {
    return String(actual ?? "").trim().toLocaleLowerCase("es") === esperado.toLocaleLowerCase("es");
}

function claseEstado(estado) {
    if (esEstado(estado, "Disponible")) return "estado-disponible";
    if (esEstado(estado, "Entregada")) return "estado-entregada";
    return "estado-proceso";
}

function obtenerMensajeError(datos, estadoHttp) {
    const errores = datos?.errores && typeof datos.errores === "object"
        ? Object.values(datos.errores).flat().filter(Boolean)
        : [];

    if (errores.length > 1) return [...new Set(errores)].join(" ");

    return datos?.mensaje || errores[0] || datos?.title || datos?.detail || `Error HTTP ${estadoHttp}`;
}

async function solicitarAPI(url, opciones = {}) {
    const respuesta = await fetch(url, {
        credentials: "same-origin",
        cache: "no-store",
        ...opciones,
        headers: {
            Accept: "application/json",
            ...(opciones.body ? { "Content-Type": "application/json" } : {}),
            ...opciones.headers
        }
    });

    const contenido = await respuesta.text();
    let datos = null;
    if (contenido) {
        try { datos = JSON.parse(contenido); }
        catch { datos = { mensaje: contenido }; }
    }

    if (!respuesta.ok) {
        throw new Error(obtenerMensajeError(datos, respuesta.status));
    }

    return datos;
}

async function cargarCategorias() {
    categorias = await solicitarAPI(API.categorias);
    selectCategoria.innerHTML = '<option value="">Selecciona una categoría</option>';
    categorias.forEach(categoria => {
        const opcion = document.createElement("option");
        opcion.value = categoria.idCategoria;
        opcion.textContent = categoria.nombre;
        selectCategoria.appendChild(opcion);
    });
}

async function cargarDonantes() {
    donantes = await solicitarAPI(API.donantes);
    selectDonante.innerHTML = '<option value="">Selecciona un donante</option>';
    donantes.forEach(donante => {
        const opcion = document.createElement("option");
        opcion.value = donante.id_usuario;
        opcion.textContent = donante.nombreCompleto;
        selectDonante.appendChild(opcion);
    });
}

async function cargarBeneficiarios() {
    beneficiarios = await solicitarAPI(API.beneficiarios);
    selectBeneficiario.innerHTML = '<option value="">Selecciona un ciudadano</option>';
    beneficiarios.forEach(persona => {
        const opcion = document.createElement("option");
        opcion.value = persona.idUsuario;
        opcion.textContent = `${persona.nombreCompleto} (${persona.correo})`;
        selectBeneficiario.appendChild(opcion);
    });
}

async function cargarPuntosEntrega() {
    const datos = await solicitarAPI(API.puntosEntrega);
    puntosEntrega = Array.isArray(datos) ? datos : [];
    selectPuntoEntrega.innerHTML = puntosEntrega.length
        ? '<option value="">Sin punto de entrega definido</option>'
        : '<option value="">No hay ubicaciones registradas (puedes crearlas en Ubicaciones)</option>';
    puntosEntrega.forEach(punto => {
        const opcion = document.createElement("option");
        opcion.value = punto.idUbicacion;
        opcion.textContent = punto.nombre;
        selectPuntoEntrega.appendChild(opcion);
    });
}

async function cargarDonaciones() {
    tabla.innerHTML = '<tr><td colspan="7" class="sin-resultados">Cargando donaciones...</td></tr>';
    donaciones = await solicitarAPI(API.donaciones);
    renderizarDonaciones();
}

function actualizarResumen() {
    document.getElementById("totalDonaciones").textContent = donaciones.length;
    document.getElementById("totalDisponibles").textContent = donaciones.filter(d => esEstado(d.estado, "Disponible")).length;
    document.getElementById("totalEntregadas").textContent = donaciones.filter(d => esEstado(d.estado, "Entregada")).length;
}

function botonesAccion(d) {
    const ver = `<button class="btn-accion" data-accion="ver" data-id="${d.idDonacion}" aria-label="Ver detalles" title="Ver detalles">◉</button>`;
    if (esEstado(d.estado, "Disponible")) {
        return `${ver}
            <button class="btn-accion" data-accion="editar" data-id="${d.idDonacion}" aria-label="Editar" title="Editar">✎</button>
            <button class="btn-accion" data-accion="asignar" data-id="${d.idDonacion}" aria-label="Asignar beneficiario" title="Asignar beneficiario">♙</button>
            <button class="btn-accion eliminar" data-accion="eliminar" data-id="${d.idDonacion}" aria-label="Eliminar" title="Eliminar">×</button>`;
    }
    if (esEstado(d.estado, "En proceso")) {
        const entregar = d.idUsuarioReceptor && d.fechaReserva
            ? `<button class="btn-accion" data-accion="entregar" data-id="${d.idDonacion}" aria-label="Registrar entrega" title="Registrar entrega">✓</button>`
            : "";
        return `${ver}${entregar}
            <button class="btn-accion eliminar" data-accion="liberar" data-id="${d.idDonacion}" aria-label="Cancelar asignación" title="Cancelar asignación">↶</button>`;
    }
    return ver;
}

function renderizarDonaciones() {
    const termino = buscar.value.trim().toLocaleLowerCase("es");
    const resultados = donaciones.filter(d => {
        const coincideTexto = [d.titulo, d.nombreCategoria, d.nombreDonante, d.nombreBeneficiario, d.puntoEntrega, d.idDonacion]
            .some(valor => String(valor ?? "").toLocaleLowerCase("es").includes(termino));
        const coincideEstado = !filtroEstado.value || esEstado(d.estado, filtroEstado.value);
        return coincideTexto && coincideEstado;
    });

    tabla.innerHTML = resultados.length ? resultados.map(d => `
        <tr>
            <td><div class="nombre-registro"><div class="registro-icono" aria-hidden="true">♡</div><div><strong>${escapar(d.titulo)}</strong><small>ID: ${escapar(d.idDonacion)}${d.puntoEntrega ? ` · Entrega: ${escapar(d.puntoEntrega)}` : ""}</small></div></div></td>
            <td>${escapar(d.nombreCategoria || "Sin categoría")}</td>
            <td>${escapar(d.nombreDonante || "Sin donante")}</td>
            <td>${escapar(d.nombreBeneficiario || "Sin asignar")}</td>
            <td>${formatoFecha(d.fechaPublicacion)}</td>
            <td><span class="estado ${claseEstado(d.estado)}">${escapar(d.estado || "Sin estado")}</span></td>
            <td><div class="acciones">${botonesAccion(d)}</div></td>
        </tr>`).join("") : '<tr><td colspan="7" class="sin-resultados">No se encontraron donaciones.</td></tr>';

    document.getElementById("textoResultados").textContent = `Mostrando ${resultados.length} de ${donaciones.length} registros`;
    actualizarResumen();
}

function limpiarFormulario() {
    formulario.reset();
    document.getElementById("donacionId").value = "";
    document.getElementById("fechaDonacion").value = obtenerFechaLocal();
    document.getElementById("tituloModal").textContent = "Nueva donación";
    mensaje.textContent = "";
    mensaje.style.color = "";
}

function abrirNueva() {
    limpiarFormulario();
    modal.showModal();
}

function editarDonacion(id) {
    const d = donaciones.find(item => item.idDonacion === id);
    if (!d || !esEstado(d.estado, "Disponible")) return;

    limpiarFormulario();
    document.getElementById("tituloModal").textContent = "Editar donación";
    document.getElementById("donacionId").value = d.idDonacion;
    document.getElementById("nombreDonacion").value = d.titulo;
    selectCategoria.value = d.idCategoria ?? "";
    selectDonante.value = d.idUsuario ?? "";
    selectPuntoEntrega.value = d.idUbicacion ?? "";
    document.getElementById("fechaDonacion").value = d.fechaPublicacion ? String(d.fechaPublicacion).slice(0, 10) : obtenerFechaLocal();
    document.getElementById("descripcionDonacion").value = d.descripcion ?? "";
    modal.showModal();
}

function verDetalles(id) {
    const d = donaciones.find(item => item.idDonacion === id);
    if (!d) return;

    document.getElementById("detalleNombre").textContent = d.titulo;
    const campos = [
        ["ID", d.idDonacion],
        ["Categoría", d.nombreCategoria],
        ["Donante", d.nombreDonante],
        ["Beneficiario", d.nombreBeneficiario || "Sin asignar"],
        ["Punto de entrega", d.puntoEntrega || "Sin punto de entrega definido"],
        ["Fecha de publicación", formatoFecha(d.fechaPublicacion)],
        ["Fecha de asignación", formatoFecha(d.fechaReserva)],
        ["Fecha de entrega", formatoFecha(d.fechaEntrega)],
        ["Estado", d.estado],
        ["Descripción", d.descripcion || "Sin descripción"]
    ];

    document.getElementById("contenidoDetalles").innerHTML = campos.map(([titulo, valor]) => `
        <div class="detalle-item"><span>${escapar(titulo)}</span><p>${escapar(valor)}</p></div>
    `).join("");
    modalDetalles.showModal();
}

function abrirAsignacion(id) {
    const d = donaciones.find(item => item.idDonacion === id);
    if (!d || !esEstado(d.estado, "Disponible")) return;

    document.getElementById("donacionAsignarId").value = d.idDonacion;
    document.getElementById("textoDonacionAsignar").textContent = `Donación: ${d.titulo}. Elige un ciudadano distinto del donante.`;
    // El donante no puede ser su propio beneficiario (el servidor también lo valida).
    Array.from(selectBeneficiario.options).forEach(opcion => {
        opcion.disabled = opcion.value !== "" && Number(opcion.value) === d.idUsuario;
    });
    selectBeneficiario.value = "";
    document.getElementById("mensajeAsignar").textContent = "";
    modalAsignar.showModal();
}

async function eliminarDonacion(id) {
    const d = donaciones.find(item => item.idDonacion === id);
    if (!d) return;
    const confirmado = await Modales.confirmar({
        titulo: "¿Eliminar la donación?",
        mensaje: `Se eliminará la donación «${d.titulo}».`,
        textoConfirmar: "Eliminar donación"
    });
    if (!confirmado) return;

    try {
        const r = await solicitarAPI(`${API.donaciones}/${id}`, { method: "DELETE" });
        await cargarDonaciones();
        alert(r?.mensaje || "Donación eliminada correctamente.");
    } catch (error) {
        alert(`No se pudo eliminar la donación:\n${error.message}`);
    }
}

async function ejecutarAccion(id, accion, confirmacion) {
    if (confirmacion && !(await Modales.confirmar({ titulo: "Confirmar acción", mensaje: confirmacion, textoConfirmar: "Confirmar", textoCancelar: "Volver", tipo: "info" }))) return;
    try {
        const resultado = await solicitarAPI(`${API.donaciones}/${id}/${accion}`, { method: "PUT" });
        await cargarDonaciones();
        alert(resultado?.mensaje || "Operación completada.");
    } catch (error) {
        alert(error.message);
    }
}

formulario.addEventListener("submit", async evento => {
    evento.preventDefault();
    if (!formulario.reportValidity()) return;

    const id = document.getElementById("donacionId").value;
    const registro = {
        titulo: document.getElementById("nombreDonacion").value.trim(),
        idCategoria: Number(selectCategoria.value),
        idUsuario: Number(selectDonante.value),
        idUbicacion: selectPuntoEntrega.value ? Number(selectPuntoEntrega.value) : null,
        fechaPublicacion: document.getElementById("fechaDonacion").value,
        descripcion: document.getElementById("descripcionDonacion").value.trim()
    };

    const boton = formulario.querySelector('button[type="submit"]');
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        const resultado = await solicitarAPI(id ? `${API.donaciones}/${id}` : API.donaciones, {
            method: id ? "PUT" : "POST",
            body: JSON.stringify(registro)
        });
        modal.close();
        await cargarDonaciones();
        alert(resultado?.mensaje || "Donación guardada correctamente.");
    } catch (error) {
        mensaje.style.color = "#c0392b";
        mensaje.textContent = error.message;
    } finally {
        boton.disabled = false;
        boton.textContent = "Guardar donación";
    }
});

formularioAsignar.addEventListener("submit", async evento => {
    evento.preventDefault();
    if (!formularioAsignar.reportValidity()) return;

    const id = Number(document.getElementById("donacionAsignarId").value);
    const idUsuarioReceptor = Number(selectBeneficiario.value);
    const boton = document.getElementById("btnConfirmarAsignacion");
    boton.disabled = true;
    boton.textContent = "Asignando...";

    try {
        const resultado = await solicitarAPI(`${API.donaciones}/${id}/asignar`, {
            method: "PUT",
            body: JSON.stringify({ idUsuarioReceptor })
        });
        modalAsignar.close();
        await cargarDonaciones();
        alert(resultado?.mensaje || "Beneficiario asignado correctamente.");
    } catch (error) {
        document.getElementById("mensajeAsignar").textContent = error.message;
        document.getElementById("mensajeAsignar").style.color = "#c0392b";
    } finally {
        boton.disabled = false;
        boton.textContent = "Asignar donación";
    }
});

document.getElementById("btnNueva").addEventListener("click", abrirNueva);
document.getElementById("btnCerrar").addEventListener("click", () => modal.close());
document.getElementById("btnCancelar").addEventListener("click", () => modal.close());
document.getElementById("btnCerrarDetalle").addEventListener("click", () => modalDetalles.close());
document.getElementById("btnCerrarAsignar").addEventListener("click", () => modalAsignar.close());
document.getElementById("btnCancelarAsignar").addEventListener("click", () => modalAsignar.close());
buscar.addEventListener("input", renderizarDonaciones);
filtroEstado.addEventListener("change", renderizarDonaciones);
document.getElementById("btnLimpiarFiltros").addEventListener("click", () => {
    buscar.value = "";
    filtroEstado.value = "";
    renderizarDonaciones();
});

tabla.addEventListener("click", evento => {
    const boton = evento.target.closest("button[data-accion]");
    if (!boton) return;

    const id = Number(boton.dataset.id);
    switch (boton.dataset.accion) {
        case "ver": verDetalles(id); break;
        case "editar": editarDonacion(id); break;
        case "eliminar": eliminarDonacion(id); break;
        case "asignar": abrirAsignacion(id); break;
        case "entregar": ejecutarAccion(id, "entregar", "¿Confirmas que la donación fue entregada al beneficiario?"); break;
        case "liberar": ejecutarAccion(id, "liberar", "¿Deseas cancelar esta asignación y devolver la donación a Disponible?"); break;
    }
});

async function inicializar() {
    try {
        await Promise.all([cargarCategorias(), cargarDonantes(), cargarBeneficiarios(), cargarPuntosEntrega()]);
        await cargarDonaciones();
    } catch (error) {
        console.error("Error al inicializar donaciones:", error);
        tabla.innerHTML = `<tr><td colspan="7" class="sin-resultados">No se pudieron cargar los datos: ${escapar(error.message)}</td></tr>`;
    }
}

inicializar();
