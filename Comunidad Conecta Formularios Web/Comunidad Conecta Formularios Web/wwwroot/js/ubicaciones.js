"use strict";

// Catálogo UBICACIONES (CRUD básico) con el departamento tomado de DEPARTAMENTOS.
const API = "/api/ubicaciones";
const API_DEPARTAMENTOS = "/api/catalogos/departamentos";

const tabla = document.getElementById("tablaUbicaciones");
const modal = document.getElementById("modalUbicacion");
const formulario = document.getElementById("formUbicacion");
const idInput = document.getElementById("ubicacionId");
const direccionInput = document.getElementById("direccionUbicacion");
const departamentoSelect = document.getElementById("departamentoUbicacion");
const latitudInput = document.getElementById("latitudUbicacion");
const longitudInput = document.getElementById("longitudUbicacion");
const mensajeModal = document.getElementById("mensajeModal");
const mensajePagina = document.getElementById("mensajePagina");
const buscar = document.getElementById("buscarUbicacion");
const filtroDepartamento = document.getElementById("filtroDepartamento");
const btnUbicacionActual = document.getElementById("btnUbicacionActual");

let ubicaciones = [];
let departamentos = [];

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

function mensaje(elemento, texto, tipo = false) {
    elemento.textContent = texto || "";
    elemento.classList.toggle("exito", tipo === true);
    elemento.classList.toggle("info", tipo === "info");
}

function formatoCoordenada(valor) {
    return valor === null || valor === undefined || valor === "" ? "" : Number(valor).toFixed(5);
}

function llenarDepartamentos() {
    const opciones = departamentos
        .map(d => `<option value="${escapar(d.nombre)}">${escapar(d.nombre)}</option>`)
        .join("");

    departamentoSelect.innerHTML = `<option value="">Selecciona un departamento</option>${opciones}`;
    filtroDepartamento.innerHTML = `<option value="">Todos los departamentos</option>${opciones}`;
}

function actualizarResumen() {
    document.getElementById("totalUbicaciones").textContent = ubicaciones.length;
    document.getElementById("totalEnUso").textContent = ubicaciones.filter(u => Number(u.totalUsos) > 0).length;
    document.getElementById("totalConCoordenadas").textContent =
        ubicaciones.filter(u => u.latitud !== null && u.latitud !== undefined && u.longitud !== null && u.longitud !== undefined).length;
}

function detalleUso(u) {
    const partes = [
        ["solicitudes", u.solicitudes],
        ["ofertas", u.ofertas],
        ["donaciones", u.donaciones],
        ["mascotas", u.mascotas],
        ["reportes", u.reportes],
        ["actividades", u.actividades]
    ].filter(([, total]) => Number(total) > 0);

    return partes.length
        ? partes.map(([nombre, total]) => `${total} ${nombre}`).join(" · ")
        : "Sin uso";
}

function renderizar() {
    const texto = normalizar(buscar.value);
    const departamento = filtroDepartamento.value;

    const filas = ubicaciones.filter(u => {
        const coincideTexto = !texto || normalizar(`${u.direccion} ${u.departamento || ""}`).includes(texto);
        const coincideDepartamento = !departamento || normalizar(u.departamento) === normalizar(departamento);
        return coincideTexto && coincideDepartamento;
    });

    tabla.innerHTML = filas.length ? filas.map(u => {
        const total = Number(u.totalUsos) || 0;
        const tieneCoordenadas = u.latitud !== null && u.latitud !== undefined && u.longitud !== null && u.longitud !== undefined;
        const bloqueo = total > 0 ? `No se puede eliminar: ${total} registro(s) la utilizan` : "Eliminar";

        return `<tr>
            <td><strong>${escapar(u.direccion)}</strong></td>
            <td>${escapar(u.departamento || "Sin departamento")}</td>
            <td>${tieneCoordenadas ? `${escapar(formatoCoordenada(u.latitud))}, ${escapar(formatoCoordenada(u.longitud))}` : "—"}</td>
            <td><span class="cat-badge ${total > 0 ? "activa" : "inactiva"}" title="${escapar(detalleUso(u))}">${total > 0 ? `${total} registro(s)` : "Sin uso"}</span>
                ${total > 0 ? `<small class="cat-detalle">${escapar(detalleUso(u))}</small>` : ""}</td>
            <td><div class="cat-acciones">
                <button type="button" class="cat-accion" data-editar="${u.idUbicacion}">Editar</button>
                <button type="button" class="cat-accion eliminar" data-eliminar="${u.idUbicacion}" title="${escapar(bloqueo)}" ${total > 0 ? "disabled" : ""}>Eliminar</button>
            </div></td>
        </tr>`;
    }).join("") : `<tr><td colspan="5" class="cat-vacio">${ubicaciones.length ? "No hay ubicaciones que coincidan con los filtros." : "Todavía no hay ubicaciones registradas."}</td></tr>`;

    document.getElementById("textoResultados").textContent = `Mostrando ${filas.length} de ${ubicaciones.length} ubicaciones`;
    actualizarResumen();
}

async function cargar() {
    tabla.innerHTML = `<tr><td colspan="5" class="cat-vacio">Cargando ubicaciones...</td></tr>`;
    try {
        const datos = await peticion(API);
        ubicaciones = Array.isArray(datos) ? datos : [];
        renderizar();
    } catch (error) {
        tabla.innerHTML = `<tr><td colspan="5" class="cat-vacio">${escapar(error.message)}</td></tr>`;
        mensaje(mensajePagina, error.message);
    }
}

async function cargarDepartamentos() {
    const datos = await peticion(API_DEPARTAMENTOS);
    departamentos = Array.isArray(datos) ? datos : [];
    llenarDepartamentos();
}

function abrirModal(ubicacion = null) {
    formulario.reset();
    idInput.value = ubicacion?.idUbicacion || "";
    direccionInput.value = ubicacion?.direccion || "";
    departamentoSelect.value = departamentos.find(d => normalizar(d.nombre) === normalizar(ubicacion?.departamento))?.nombre || "";
    latitudInput.value = ubicacion?.latitud ?? "";
    longitudInput.value = ubicacion?.longitud ?? "";
    document.getElementById("tituloModal").textContent = ubicacion ? "Editar ubicación" : "Nueva ubicación";
    mensaje(mensajeModal, ubicacion && Number(ubicacion.totalUsos) > 0
        ? `Esta ubicación está en uso (${detalleUso(ubicacion)}). Los cambios se verán en esos registros.`
        : "", "info");
    Modales.abrir(modal);
    direccionInput.focus();
}

function leerCoordenada(input) {
    const texto = input.value.trim();
    if (!texto) return null;
    const valor = Number(texto);
    return Number.isFinite(valor) ? Math.round(valor * 1e7) / 1e7 : NaN;
}

formulario.addEventListener("submit", async event => {
    event.preventDefault();
    mensaje(mensajeModal, "");

    if (!formulario.reportValidity()) return;

    const direccion = direccionInput.value.trim().replace(/\s+/g, " ");
    const latitud = leerCoordenada(latitudInput);
    const longitud = leerCoordenada(longitudInput);

    if (direccion.length < 5) {
        mensaje(mensajeModal, "La dirección debe tener al menos 5 caracteres.");
        direccionInput.setAttribute("aria-invalid", "true");
        direccionInput.focus();
        return;
    }

    if (!departamentoSelect.value) {
        mensaje(mensajeModal, "Selecciona un departamento.");
        departamentoSelect.setAttribute("aria-invalid", "true");
        departamentoSelect.focus();
        return;
    }

    if (Number.isNaN(latitud) || Number.isNaN(longitud) || (latitud === null) !== (longitud === null)) {
        mensaje(mensajeModal, "Indica latitud y longitud válidas juntas o deja ambas vacías.");
        const campoInvalido = Number.isNaN(latitud) || latitud === null ? latitudInput : longitudInput;
        campoInvalido.setAttribute("aria-invalid", "true");
        campoInvalido.focus();
        return;
    }

    const id = idInput.value;
    const boton = document.getElementById("btnGuardar");
    boton.disabled = true;

    try {
        const resultado = await peticion(id ? `${API}/${id}` : API, {
            method: id ? "PUT" : "POST",
            body: JSON.stringify({
                direccion,
                departamento: departamentoSelect.value,
                latitud,
                longitud
            })
        });
        modal.close();
        await cargar();
        mensaje(mensajePagina, resultado?.mensaje || "Ubicación guardada correctamente.", true);
    } catch (error) {
        mensaje(mensajeModal, error.message);
    } finally {
        boton.disabled = false;
    }
});

btnUbicacionActual.addEventListener("click", () => {
    if (!("geolocation" in navigator)) {
        mensaje(mensajeModal, "Tu navegador no permite obtener la ubicación. Escribe las coordenadas o déjalas vacías.");
        return;
    }

    btnUbicacionActual.disabled = true;
    mensaje(mensajeModal, "Obteniendo tu ubicación...", "info");

    navigator.geolocation.getCurrentPosition(
        posicion => {
            latitudInput.value = posicion.coords.latitude.toFixed(7);
            longitudInput.value = posicion.coords.longitude.toFixed(7);
            latitudInput.removeAttribute("aria-invalid");
            longitudInput.removeAttribute("aria-invalid");
            mensaje(mensajeModal, "Coordenadas añadidas. Revisa que correspondan a la dirección antes de guardar.", true);
            btnUbicacionActual.disabled = false;
        },
        () => {
            mensaje(mensajeModal, "No se pudo obtener la ubicación (permiso denegado o no disponible). Puedes escribir las coordenadas o dejarlas vacías.");
            btnUbicacionActual.disabled = false;
        },
        { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 }
    );
});

async function eliminar(id) {
    const ubicacion = ubicaciones.find(u => u.idUbicacion === Number(id));
    if (!ubicacion) return;

    const confirmado = await Modales.confirmar({
        titulo: "¿Eliminar la ubicación?",
        mensaje: `Se eliminará «${ubicacion.direccion}». Esta acción no se puede deshacer.`,
        textoConfirmar: "Eliminar ubicación"
    });

    if (!confirmado) return;

    try {
        const resultado = await peticion(`${API}/${id}`, { method: "DELETE" });
        await cargar();
        mensaje(mensajePagina, resultado?.mensaje || "Ubicación eliminada correctamente.", true);
    } catch (error) {
        mensaje(mensajePagina, error.message);
    }
}

tabla.addEventListener("click", event => {
    const boton = event.target.closest("button");
    if (!boton || boton.disabled) return;

    if (boton.dataset.editar) abrirModal(ubicaciones.find(u => u.idUbicacion === Number(boton.dataset.editar)));
    if (boton.dataset.eliminar) eliminar(boton.dataset.eliminar);
});

document.getElementById("btnNuevaUbicacion").addEventListener("click", () => abrirModal());
document.getElementById("btnCerrarModal").addEventListener("click", () => modal.close());
document.getElementById("btnCancelar").addEventListener("click", () => modal.close());
buscar.addEventListener("input", renderizar);
filtroDepartamento.addEventListener("change", renderizar);

(async () => {
    try {
        await cargarDepartamentos();
    } catch (error) {
        mensaje(mensajePagina, `No se pudieron cargar los departamentos: ${error.message}`);
    }
    await cargar();
})();
