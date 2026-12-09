"use strict";

// Catálogo HABILIDADES (CRUD básico) con conteo de perfiles en USUARIO_HABILIDADES.
const API = "/api/habilidades";

const tabla = document.getElementById("tablaHabilidades");
const modal = document.getElementById("modalHabilidad");
const formulario = document.getElementById("formHabilidad");
const idInput = document.getElementById("habilidadId");
const nombreInput = document.getElementById("nombreHabilidad");
const mensajeModal = document.getElementById("mensajeModal");
const mensajePagina = document.getElementById("mensajePagina");
const buscar = document.getElementById("buscarHabilidad");
const filtroUso = document.getElementById("filtroUso");
const modalUsuarios = document.getElementById("modalUsuarios");
const tablaUsuarios = document.getElementById("tablaUsuariosHabilidad");

let habilidades = [];

function escapar(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#039;" })[c]);
}

function normalizar(texto) {
    return String(texto ?? "")
        .normalize("NFD")
        .replace(/[̀-ͯ]/g, "")
        .trim()
        .toLocaleLowerCase("es");
}

async function peticion(url, opciones = {}) {
    const respuesta = await fetch(url, {
        credentials: "same-origin",
        cache: "no-store",
        ...opciones,
        headers: {
            Accept: "application/json",
            ...(opciones.body ? { "Content-Type": "application/json" } : {}),
            ...(opciones.headers || {})
        }
    });

    const tipo = respuesta.headers.get("content-type") || "";
    const datos = tipo.includes("application/json") ? await respuesta.json() : await respuesta.text();

    if (!respuesta.ok) {
        if (datos && typeof datos === "object") {
            const errores = datos.errores && typeof datos.errores === "object"
                ? [...new Set(Object.values(datos.errores).flat().filter(Boolean))]
                : [];
            throw new Error((errores.length > 1 ? errores.join(" ") : null) || datos.mensaje || errores[0] || datos.title || "No se pudo completar la operación.");
        }
        throw new Error(datos || "No se pudo completar la operación.");
    }

    return datos;
}

function mensaje(elemento, texto, exito = false) {
    elemento.textContent = texto || "";
    elemento.classList.toggle("exito", exito);
}

function actualizarResumen() {
    const enUso = habilidades.filter(h => Number(h.totalUsuarios) > 0).length;
    document.getElementById("totalHabilidades").textContent = habilidades.length;
    document.getElementById("totalEnUso").textContent = enUso;
    document.getElementById("totalSinUso").textContent = habilidades.length - enUso;
}

function renderizar() {
    const texto = normalizar(buscar.value);
    const uso = filtroUso.value;

    const filas = habilidades.filter(h => {
        const coincideTexto = !texto || normalizar(h.nombreHabilidad).includes(texto);
        const total = Number(h.totalUsuarios) || 0;
        const coincideUso = !uso || (uso === "en-uso" ? total > 0 : total === 0);
        return coincideTexto && coincideUso;
    });

    tabla.innerHTML = filas.length ? filas.map(h => {
        const total = Number(h.totalUsuarios) || 0;
        const bloqueo = total > 0 ? `No se puede eliminar: ${total} perfil(es) la tienen registrada` : "Eliminar";

        return `<tr>
            <td><strong>${escapar(h.nombreHabilidad)}</strong></td>
            <td><span class="cat-badge ${total > 0 ? "activa" : "inactiva"}">${total} perfil(es)</span></td>
            <td><div class="cat-acciones">
                <button type="button" class="cat-accion" data-editar="${h.idHabilidad}">Editar</button>
                <button type="button" class="cat-accion" data-usuarios="${h.idHabilidad}" ${total > 0 ? "" : "disabled"}>Ver perfiles</button>
                <button type="button" class="cat-accion eliminar" data-eliminar="${h.idHabilidad}" title="${escapar(bloqueo)}" ${total > 0 ? "disabled" : ""}>Eliminar</button>
            </div></td>
        </tr>`;
    }).join("") : `<tr><td colspan="3" class="cat-vacio">${habilidades.length ? "No hay habilidades que coincidan con los filtros." : "Todavía no hay habilidades registradas."}</td></tr>`;

    document.getElementById("textoResultados").textContent = `Mostrando ${filas.length} de ${habilidades.length} habilidades`;
    actualizarResumen();
}

async function cargar() {
    tabla.innerHTML = `<tr><td colspan="3" class="cat-vacio">Cargando habilidades...</td></tr>`;
    try {
        const datos = await peticion(API);
        habilidades = Array.isArray(datos) ? datos : [];
        renderizar();
    } catch (error) {
        tabla.innerHTML = `<tr><td colspan="3" class="cat-vacio">${escapar(error.message)}</td></tr>`;
        mensaje(mensajePagina, error.message);
    }
}

function abrirModal(habilidad = null) {
    formulario.reset();
    idInput.value = habilidad?.idHabilidad || "";
    nombreInput.value = habilidad?.nombreHabilidad || "";
    document.getElementById("tituloModal").textContent = habilidad ? "Editar habilidad" : "Nueva habilidad";
    mensaje(mensajeModal, "");
    Modales.abrir(modal);
    nombreInput.focus();
}

formulario.addEventListener("submit", async event => {
    event.preventDefault();
    mensaje(mensajeModal, "");

    const nombre = nombreInput.value.trim().replace(/\s+/g, " ");

    if (nombre.length < 3 || nombre.length > 50) {
        mensaje(mensajeModal, "El nombre debe tener entre 3 y 50 caracteres.");
        nombreInput.setAttribute("aria-invalid", "true");
        nombreInput.focus();
        return;
    }

    const id = idInput.value;
    const repetida = habilidades.some(h => normalizar(h.nombreHabilidad) === normalizar(nombre) && String(h.idHabilidad) !== id);

    if (repetida) {
        mensaje(mensajeModal, "Ya existe una habilidad con ese nombre.");
        nombreInput.setAttribute("aria-invalid", "true");
        nombreInput.focus();
        return;
    }

    const boton = document.getElementById("btnGuardar");
    boton.disabled = true;

    try {
        const resultado = await peticion(id ? `${API}/${id}` : API, {
            method: id ? "PUT" : "POST",
            body: JSON.stringify({ nombreHabilidad: nombre })
        });
        modal.close();
        await cargar();
        mensaje(mensajePagina, resultado?.mensaje || "Habilidad guardada correctamente.", true);
    } catch (error) {
        mensaje(mensajeModal, error.message);
    } finally {
        boton.disabled = false;
    }
});

async function eliminar(id) {
    const habilidad = habilidades.find(h => h.idHabilidad === Number(id));
    if (!habilidad) return;

    const confirmado = await Modales.confirmar({
        titulo: "¿Eliminar la habilidad?",
        mensaje: `Se eliminará «${habilidad.nombreHabilidad}». Esta acción no se puede deshacer.`,
        textoConfirmar: "Eliminar habilidad"
    });

    if (!confirmado) return;

    try {
        const resultado = await peticion(`${API}/${id}`, { method: "DELETE" });
        await cargar();
        mensaje(mensajePagina, resultado?.mensaje || "Habilidad eliminada correctamente.", true);
    } catch (error) {
        mensaje(mensajePagina, error.message);
    }
}

async function verUsuarios(id) {
    const habilidad = habilidades.find(h => h.idHabilidad === Number(id));
    if (!habilidad) return;

    document.getElementById("tituloUsuarios").textContent = habilidad.nombreHabilidad;
    tablaUsuarios.innerHTML = `<tr><td colspan="3" class="cat-vacio">Cargando perfiles...</td></tr>`;
    Modales.abrir(modalUsuarios);

    try {
        const usuarios = await peticion(`${API}/${id}/usuarios`);
        tablaUsuarios.innerHTML = Array.isArray(usuarios) && usuarios.length
            ? usuarios.map(u => `<tr><td>${escapar(u.nombreCompleto)}</td><td>${escapar(u.departamento)}</td><td>${escapar(u.rol || "Sin rol")}</td></tr>`).join("")
            : `<tr><td colspan="3" class="cat-vacio">Ningún perfil tiene esta habilidad.</td></tr>`;
    } catch (error) {
        tablaUsuarios.innerHTML = `<tr><td colspan="3" class="cat-vacio">${escapar(error.message)}</td></tr>`;
    }
}

tabla.addEventListener("click", event => {
    const boton = event.target.closest("button");
    if (!boton || boton.disabled) return;

    if (boton.dataset.editar) abrirModal(habilidades.find(h => h.idHabilidad === Number(boton.dataset.editar)));
    if (boton.dataset.usuarios) verUsuarios(boton.dataset.usuarios);
    if (boton.dataset.eliminar) eliminar(boton.dataset.eliminar);
});

document.getElementById("btnNuevaHabilidad").addEventListener("click", () => abrirModal());
document.getElementById("btnCerrarModal").addEventListener("click", () => modal.close());
document.getElementById("btnCancelar").addEventListener("click", () => modal.close());
document.getElementById("btnCerrarUsuarios").addEventListener("click", () => modalUsuarios.close());
buscar.addEventListener("input", renderizar);
filtroUso.addEventListener("change", renderizar);

cargar();
