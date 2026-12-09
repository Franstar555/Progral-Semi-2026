"use strict";

const API = "/api/categorias";
const tabla = document.getElementById("tablaCategorias");
const modal = document.getElementById("modalCategoria");
const formulario = document.getElementById("formCategoria");
const idInput = document.getElementById("categoriaId");
const nombreInput = document.getElementById("nombreCategoria");
const descripcionInput = document.getElementById("descripcionCategoria");
const estadoInput = document.getElementById("estadoCategoria");
const mensajeModal = document.getElementById("mensajeModal");
const mensajePagina = document.getElementById("mensajePagina");
const buscar = document.getElementById("buscarCategoria");
const filtroEstado = document.getElementById("filtroEstado");
let categorias = [];

function escapar(valor) { return String(valor ?? "").replace(/[&<>"']/g, c => ({ "&":"&amp;", "<":"&lt;", ">":"&gt;", '"':"&quot;", "'":"&#039;" })[c]); }

async function peticion(url, opciones = {}) {
    const respuesta = await fetch(url, { credentials: "same-origin", ...opciones, headers: { "Content-Type": "application/json", ...(opciones.headers || {}) } });
    const tipo = respuesta.headers.get("content-type") || "";
    const datos = tipo.includes("application/json") ? await respuesta.json() : await respuesta.text();
    if (!respuesta.ok) throw new Error(datos && typeof datos === "object" ? datos.mensaje || datos.title || "No se pudo completar la operación." : datos || "No se pudo completar la operación.");
    return datos;
}

function mensaje(elemento, texto, exito = false) { elemento.textContent = texto || ""; elemento.classList.toggle("exito", exito); }

function actualizarResumen() {
    document.getElementById("totalCategorias").textContent = categorias.length;
    document.getElementById("totalActivas").textContent = categorias.filter(x => x.estado === true).length;
    document.getElementById("totalInactivas").textContent = categorias.filter(x => x.estado !== true).length;
}

function renderizar() {
    const texto = buscar.value.trim().toLocaleLowerCase("es");
    const estado = filtroEstado.value;
    const filas = categorias.filter(x => {
        const coincideTexto = !texto || `${x.nombre} ${x.descripcion || ""}`.toLocaleLowerCase("es").includes(texto);
        const coincideEstado = !estado || String(x.estado === true) === estado;
        return coincideTexto && coincideEstado;
    });
    tabla.innerHTML = filas.length ? filas.map(x => `
        <tr><td><strong>${escapar(x.nombre)}</strong></td><td>${escapar(x.descripcion || "Sin descripción")}</td><td><span class="cat-badge ${x.estado ? "activa" : "inactiva"}">${x.estado ? "Activa" : "Inactiva"}</span></td><td><div class="cat-acciones"><button type="button" class="cat-accion" data-editar="${x.idCategoria}">Editar</button><button type="button" class="cat-accion" data-estado="${x.idCategoria}">${x.estado ? "Desactivar" : "Activar"}</button><button type="button" class="cat-accion eliminar" data-eliminar="${x.idCategoria}">Eliminar</button></div></td></tr>
    `).join("") : `<tr><td colspan="4" class="cat-vacio">No hay categorías que coincidan con los filtros.</td></tr>`;
    document.getElementById("textoResultados").textContent = `Mostrando ${filas.length} de ${categorias.length} categorías`;
    actualizarResumen();
}

async function cargar() {
    tabla.innerHTML = `<tr><td colspan="4" class="cat-vacio">Cargando categorías...</td></tr>`;
    try { categorias = await peticion(API); renderizar(); mensaje(mensajePagina, ""); }
    catch (error) { tabla.innerHTML = `<tr><td colspan="4" class="cat-vacio">${escapar(error.message)}</td></tr>`; mensaje(mensajePagina, error.message); }
}

function abrirNueva() {
    formulario.reset(); idInput.value = ""; estadoInput.checked = true;
    document.getElementById("tituloModal").textContent = "Nueva categoría";
    mensaje(mensajeModal, ""); Modales.abrir(modal); nombreInput.focus();
}

function abrirEdicion(id) {
    const item = categorias.find(x => x.idCategoria === Number(id));
    if (!item) return;
    idInput.value = item.idCategoria; nombreInput.value = item.nombre; descripcionInput.value = item.descripcion || ""; estadoInput.checked = item.estado === true;
    document.getElementById("tituloModal").textContent = "Editar categoría";
    mensaje(mensajeModal, ""); Modales.abrir(modal); nombreInput.focus();
}

formulario.addEventListener("submit", async event => {
    event.preventDefault(); mensaje(mensajeModal, "");
    const nombre = nombreInput.value.trim();
    if (!nombre) { mensaje(mensajeModal, "El nombre es obligatorio."); nombreInput.setAttribute("aria-invalid", "true"); nombreInput.focus(); return; }
    const datos = { nombre, descripcion: descripcionInput.value.trim() || null, estado: estadoInput.checked };
    const boton = document.getElementById("btnGuardar"); boton.disabled = true;
    try {
        const id = idInput.value;
        await peticion(id ? `${API}/${id}` : API, { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
        modal.close(); await cargar(); mensaje(mensajePagina, "Categoría guardada correctamente.", true);
    } catch (error) { mensaje(mensajeModal, error.message); }
    finally { boton.disabled = false; }
});

async function cambiarEstado(id) {
    const item = categorias.find(x => x.idCategoria === Number(id));
    if (!item) return;
    try {
        await peticion(`${API}/${id}`, { method: "PUT", body: JSON.stringify({ nombre: item.nombre, descripcion: item.descripcion, estado: !item.estado }) });
        await cargar(); mensaje(mensajePagina, `Categoría ${item.estado ? "desactivada" : "activada"} correctamente.`, true);
    } catch (error) { mensaje(mensajePagina, error.message); }
}

async function eliminar(id) {
    const item = categorias.find(x => x.idCategoria === Number(id));
    if (!item) return;
    const confirmado = await Modales.confirmar({
        titulo: "¿Eliminar la categoría?",
        mensaje: `Se eliminará «${item.nombre}». Esta acción solo será posible si no tiene publicaciones relacionadas.`,
        textoConfirmar: "Eliminar categoría"
    });
    if (!confirmado) return;
    try { await peticion(`${API}/${id}`, { method: "DELETE" }); await cargar(); mensaje(mensajePagina, "Categoría eliminada correctamente.", true); }
    catch (error) { mensaje(mensajePagina, error.message); }
}

tabla.addEventListener("click", event => {
    const editar = event.target.closest("[data-editar]");
    const estado = event.target.closest("[data-estado]");
    const borrar = event.target.closest("[data-eliminar]");
    if (editar) abrirEdicion(editar.dataset.editar);
    if (estado) cambiarEstado(estado.dataset.estado);
    if (borrar) eliminar(borrar.dataset.eliminar);
});
document.getElementById("btnNuevaCategoria").addEventListener("click", abrirNueva);
document.getElementById("btnCerrarModal").addEventListener("click", () => modal.close());
document.getElementById("btnCancelar").addEventListener("click", () => modal.close());
buscar.addEventListener("input", renderizar);
filtroEstado.addEventListener("change", renderizar);
cargar();
