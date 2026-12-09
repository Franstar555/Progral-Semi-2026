"use strict";

const API_PERFIL = "/api/perfil";

// Formularios
const formPerfil = document.getElementById("formPerfil");
const formContrasena = document.getElementById("formContrasena");

// Datos personales
const nombresUsuario = document.getElementById("nombresUsuario");
const apellidosUsuario = document.getElementById("apellidosUsuario");
const correoUsuario = document.getElementById("correoUsuario");
const telefonoUsuario = document.getElementById("telefonoUsuario");
const departamentoUsuario = document.getElementById("departamentoUsuario");
const direccionUsuario = document.getElementById("direccionUsuario");
const habilidadesUsuario = document.getElementById("habilidadesUsuario");
const biografiaUsuario = document.getElementById("biografiaUsuario");
const fotoUsuario = document.getElementById("fotoUsuario");
const archivoFotoPerfil =
    document.getElementById("archivoFotoPerfil");

const nombreArchivoPerfil =
    document.getElementById("nombreArchivoPerfil");

let urlPreviaFotoPerfilTemporal = null;

// Contraseña
const contrasenaActual = document.getElementById("contrasenaActual");
const nuevaContrasena = document.getElementById("nuevaContrasena");
const confirmarContrasena = document.getElementById("confirmarContrasena");

// Mensajes
const mensajePerfil = document.getElementById("mensajePerfil");
const mensajeContrasena = document.getElementById("mensajeContrasena");

// Presentación
const contenedorFoto = document.getElementById("contenedorFoto");
const inicialesPerfil = document.getElementById("inicialesPerfil");
const nombrePerfil = document.getElementById("nombrePerfil");
const correoPerfil = document.getElementById("correoPerfil");
const rolUsuario = document.getElementById("rolUsuario");
const fechaRegistro = document.getElementById("fechaRegistro");

// Información de cuenta
const idUsuario = document.getElementById("idUsuario");
const rolCuenta = document.getElementById("rolCuenta");
const registroCuenta = document.getElementById("registroCuenta");

const btnCancelarPerfil = document.getElementById("btnCancelarPerfil");

// Estado
let perfilActual = null;
let habilidadesDisponibles = [];

// --------------------------------------------------
// PETICIONES HTTP
// --------------------------------------------------


async function realizarPeticion(url, opciones = {}) {

    const esFormData = opciones.body instanceof FormData;

    const encabezados = {
        Accept: "application/json",

        ...(
            esFormData
                ? {}
                : { "Content-Type": "application/json" }
        ),

        ...(opciones.headers || {})
    };

    const respuesta = await fetch(url, {
        credentials: "same-origin",
        cache: "no-store",
        ...opciones,
        headers: encabezados
    });

    const tipoContenido =
        respuesta.headers.get("content-type") || "";

    let resultado = null;

    if (tipoContenido.includes("application/json")) {

        resultado = await respuesta.json();

    } else {

        resultado = await respuesta.text();
    }

    if (!respuesta.ok) {

        let mensaje =
            "Ocurrió un error al comunicarse con el servidor.";

        if (resultado && typeof resultado === "object") {

            mensaje =
                resultado.mensaje ||
                resultado.title ||
                mensaje;

            if (resultado.errors) {

                const errores = Object.values(resultado.errors)
                    .flat()
                    .join(" ");

                if (errores) {
                    mensaje += " " + errores;
                }
            }
        }

        if (respuesta.status === 401) {

            mensaje =
                "Tu sesión ha expirado. Inicia sesión nuevamente.";

        } else if (respuesta.status === 403) {

            mensaje =
                "No tienes permiso para realizar esta operación.";
        }

        throw new Error(mensaje);
    }

    return resultado;
}


// --------------------------------------------------
// MENSAJES
// --------------------------------------------------

function mostrarMensajePerfil(mensaje, tipo = "error") {
    mensajePerfil.textContent = mensaje;
    mensajePerfil.className = `mensaje ${tipo}`;
}

function mostrarMensajeContrasena(mensaje, tipo = "error") {
    mensajeContrasena.textContent = mensaje;
    mensajeContrasena.className = `mensaje ${tipo}`;
}

function limpiarMensajePerfil() {
    mensajePerfil.textContent = "";
    mensajePerfil.className = "mensaje";
}

function limpiarMensajeContrasena() {
    mensajeContrasena.textContent = "";
    mensajeContrasena.className = "mensaje";
}

// --------------------------------------------------
// FORMATO DE FECHAS
// --------------------------------------------------

function formatearFecha(valor) {
    if (!valor) return "No disponible";

    const fecha = String(valor).substring(0, 10);
    const partes = fecha.split("-");

    if (partes.length !== 3) return fecha;

    return `${partes[2]}/${partes[1]}/${partes[0]}`;
}

// --------------------------------------------------
// INICIALES
// --------------------------------------------------

function obtenerIniciales(nombres, apellidos) {
    const inicialNombre = (nombres || "").trim().charAt(0);
    const inicialApellido = (apellidos || "").trim().charAt(0);

    return (inicialNombre + inicialApellido).toUpperCase() || "CC";
}

// --------------------------------------------------
// FOTOGRAFÍA DE PERFIL
// --------------------------------------------------

function obtenerUrlFoto(valor) {
    if (!valor) return null;

    const ruta = valor.trim();

    if (/^https?:\/\//i.test(ruta)) {
        return ruta;
    }

    if (/^\/uploads\/perfiles\/[^/\\]+$/i.test(ruta)) {
        return ruta;
    }

    return null;
}


function liberarVistaPreviaPerfilTemporal() {

    if (urlPreviaFotoPerfilTemporal) {

        URL.revokeObjectURL(
            urlPreviaFotoPerfilTemporal
        );

        urlPreviaFotoPerfilTemporal = null;
    }
}

function actualizarFotoPerfil(perfil) {

    liberarVistaPreviaPerfilTemporal();

    const foto = obtenerUrlFoto(perfil.foto);

    const imagenExistente = contenedorFoto.querySelector(
        ".foto-perfil-imagen"
    );

    if (imagenExistente) {
        imagenExistente.remove();
    }

    const iniciales = obtenerIniciales(
        perfil.nombres,
        perfil.apellidos
    );

    inicialesPerfil.textContent = iniciales;
    inicialesPerfil.style.display = "";

    if (!foto) return;

    const imagen = document.createElement("img");

    imagen.src = foto;
    imagen.alt = `Fotografía de ${perfil.nombres}`;
    imagen.className = "foto-perfil-imagen";

    imagen.addEventListener("error", () => {
        imagen.remove();
        inicialesPerfil.style.display = "";
    });

    imagen.addEventListener("load", () => {
        inicialesPerfil.style.display = "none";
    });

    contenedorFoto.appendChild(imagen);
}

function mostrarVistaPreviaFotoPerfil(archivo) {

    liberarVistaPreviaPerfilTemporal();

    const imagenExistente = contenedorFoto.querySelector(
        ".foto-perfil-imagen"
    );

    if (imagenExistente) {
        imagenExistente.remove();
    }

    const url = URL.createObjectURL(archivo);

    urlPreviaFotoPerfilTemporal = url;

    const imagen = document.createElement("img");

    imagen.src = url;
    imagen.alt = "Vista previa de la nueva fotografía";
    imagen.className = "foto-perfil-imagen";

    imagen.addEventListener("load", () => {
        inicialesPerfil.style.display = "none";
    });

    imagen.addEventListener("error", () => {

        imagen.remove();

        inicialesPerfil.style.display = "";

        mostrarMensajePerfil(
            "No fue posible mostrar la fotografía seleccionada."
        );

        liberarVistaPreviaPerfilTemporal();
    });

    inicialesPerfil.style.display = "";

    contenedorFoto.appendChild(imagen);
}

archivoFotoPerfil.addEventListener("change", () => {

    const archivo = archivoFotoPerfil.files[0];

    if (!archivo) return;

    if (archivo.size > 5 * 1024 * 1024) {

        mostrarMensajePerfil(
            "La fotografía no puede superar los 5 MB."
        );

        archivoFotoPerfil.value = "";

        nombreArchivoPerfil.textContent =
            "Sin archivos seleccionados";

        if (perfilActual) {
            actualizarFotoPerfil(perfilActual);
        }

        return;
    }

    const tiposPermitidos = [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    if (!tiposPermitidos.includes(archivo.type)) {

        mostrarMensajePerfil(
            "Selecciona una imagen JPG, PNG o WEBP."
        );

        archivoFotoPerfil.value = "";

        nombreArchivoPerfil.textContent =
            "Sin archivos seleccionados";

        if (perfilActual) {
            actualizarFotoPerfil(perfilActual);
        }

        return;
    }

    nombreArchivoPerfil.textContent = archivo.name;

    limpiarMensajePerfil();

    mostrarVistaPreviaFotoPerfil(archivo);
});

// --------------------------------------------------
// PRESENTACIÓN DEL PERFIL
// --------------------------------------------------

function actualizarPresentacion(perfil) {
    const nombreCompleto =
        `${perfil.nombres} ${perfil.apellidos}`.trim();

    nombrePerfil.textContent = nombreCompleto;
    correoPerfil.textContent = perfil.correo;

    rolUsuario.textContent = perfil.rol || "Usuario";

    fechaRegistro.textContent =
        formatearFecha(perfil.fechaRegistro);

    idUsuario.textContent = perfil.idUsuario;

    rolCuenta.textContent =
        perfil.rol || "No disponible";

    registroCuenta.textContent =
        formatearFecha(perfil.fechaRegistro);

    actualizarFotoPerfil(perfil);
    if (typeof window.actualizarAvatarComunidad === "function") {

        window.actualizarAvatarComunidad(
            perfil.foto,
            perfil.nombres,
            perfil.apellidos
        );
    }
}

// --------------------------------------------------
// RENDERIZAR HABILIDADES
// --------------------------------------------------

function renderizarHabilidades(habilidadesSeleccionadas = []) {
    habilidadesUsuario.innerHTML = "";

    if (habilidadesDisponibles.length === 0) {
        const mensaje = document.createElement("p");

        mensaje.textContent = "No hay habilidades registradas.";
        habilidadesUsuario.appendChild(mensaje);

        return;
    }

    const idsSeleccionados = habilidadesSeleccionadas.map(
        habilidad => Number(habilidad.idHabilidad)
    );

    habilidadesDisponibles.forEach(habilidad => {
        const etiqueta = document.createElement("label");
        etiqueta.className = "habilidad-opcion";

        const checkbox = document.createElement("input");

        checkbox.type = "checkbox";
        checkbox.value = habilidad.idHabilidad;
        checkbox.checked = idsSeleccionados.includes(
            Number(habilidad.idHabilidad)
        );

        checkbox.name = "habilidadesIds";

        const texto = document.createElement("span");
        texto.textContent = habilidad.nombreHabilidad;

        etiqueta.appendChild(checkbox);
        etiqueta.appendChild(texto);

        habilidadesUsuario.appendChild(etiqueta);
    });
}

// --------------------------------------------------
// LLENAR FORMULARIO
// --------------------------------------------------

function llenarFormulario(perfil) {
    nombresUsuario.value = perfil.nombres || "";
    apellidosUsuario.value = perfil.apellidos || "";
    correoUsuario.value = perfil.correo || "";

    telefonoUsuario.value = perfil.telefono || "";
    seleccionarDepartamentoPerfil(perfil.departamento);
    direccionUsuario.value = perfil.direccion || "";

    biografiaUsuario.value = perfil.biografia || "";
    fotoUsuario.value = perfil.foto || "";
    archivoFotoPerfil.value = "";

    nombreArchivoPerfil.textContent =
        "Sin archivos seleccionados";

    renderizarHabilidades(perfil.habilidades || []);

    actualizarPresentacion(perfil);
}

// --------------------------------------------------
// CARGAR PERFIL DESDE SQL SERVER
// --------------------------------------------------

function normalizarTextoPerfil(valor) {
    return String(valor || "")
        .normalize("NFD")
        .replace(/[̀-ͯ]/g, "")
        .trim()
        .toLowerCase();
}

function seleccionarDepartamentoPerfil(valor) {
    if (!valor) {
        departamentoUsuario.value = "";
        return;
    }

    const buscado = normalizarTextoPerfil(valor);
    const coincidencia = Array.from(departamentoUsuario.options)
        .find(opcion => normalizarTextoPerfil(opcion.value) === buscado);

    if (coincidencia) {
        departamentoUsuario.value = coincidencia.value;
        return;
    }

    const opcionHistorica = document.createElement("option");
    opcionHistorica.value = valor;
    opcionHistorica.textContent = `${valor} (elige un departamento del catálogo)`;
    departamentoUsuario.appendChild(opcionHistorica);
    departamentoUsuario.value = valor;
}

async function cargarDepartamentosPerfil() {
    if (!departamentoUsuario || departamentoUsuario.tagName !== "SELECT") return;
    if (departamentoUsuario.options.length > 1) return;

    try {
        const departamentos = await realizarPeticion("/api/catalogos/departamentos");

        departamentos.forEach(departamento => {
            const opcion = document.createElement("option");
            opcion.value = departamento.nombre;
            opcion.textContent = departamento.nombre;
            departamentoUsuario.appendChild(opcion);
        });
    } catch (error) {
        console.warn("No fue posible cargar los departamentos:", error);
    }
}

async function cargarPerfil() {
    try {
        await cargarDepartamentosPerfil();

        const resultado = await realizarPeticion(API_PERFIL);

        perfilActual = resultado.perfil;

        habilidadesDisponibles =
            resultado.habilidadesDisponibles || [];

        llenarFormulario(perfilActual);

    } catch (error) {
        console.error("Error al cargar el perfil:", error);

        mostrarMensajePerfil(error.message);
    }
}

// --------------------------------------------------
// OBTENER HABILIDADES SELECCIONADAS
// --------------------------------------------------

function obtenerHabilidadesSeleccionadas() {
    return Array.from(
        habilidadesUsuario.querySelectorAll(
            'input[name="habilidadesIds"]:checked'
        )
    ).map(checkbox => Number(checkbox.value));
}

// --------------------------------------------------
// ACTUALIZAR INFORMACIÓN PERSONAL
// --------------------------------------------------


formPerfil.addEventListener("submit", async event => {

    event.preventDefault();

    limpiarMensajePerfil();

    const archivoSeleccionado =
        archivoFotoPerfil.files[0] || null;

    const datos = {
        nombres: nombresUsuario.value.trim(),
        apellidos: apellidosUsuario.value.trim(),
        correo: correoUsuario.value.trim(),
        telefono: telefonoUsuario.value.trim(),
        departamento: departamentoUsuario.value.trim(),
        direccion: direccionUsuario.value.trim(),
        biografia: biografiaUsuario.value.trim(),
        foto: fotoUsuario.value.trim(),
        habilidadesIds: obtenerHabilidadesSeleccionadas()
    };

    if (!datos.nombres || !datos.apellidos || !datos.correo) {

        mostrarMensajePerfil(
            "Nombres, apellidos y correo son obligatorios."
        );

        return;
    }

    const botonGuardar = formPerfil.querySelector(
        'button[type="submit"]'
    );

    botonGuardar.disabled = true;
    botonGuardar.textContent = "Guardando...";

    try {

        // Primero guardar la información personal.
        const resultado = await realizarPeticion(API_PERFIL, {
            method: "PUT",
            body: JSON.stringify(datos)
        });

        perfilActual = resultado.perfil;

        // Subir fotografía únicamente si se seleccionó una nueva.
        if (archivoSeleccionado) {

            const datosImagen = new FormData();

            datosImagen.append(
                "archivo",
                archivoSeleccionado
            );

            try {

                const resultadoFoto = await realizarPeticion(
                    `${API_PERFIL}/foto`,
                    {
                        method: "POST",
                        body: datosImagen
                    }
                );

                fotoUsuario.value = resultadoFoto.foto;

            } catch (errorFoto) {

                await cargarPerfil();

                mostrarMensajePerfil(
                    "Tus datos personales se guardaron, pero no se pudo subir la fotografía: " +
                    errorFoto.message
                );

                return;
            }
        }

        // Recuperar la información definitiva desde SQL Server.
        await cargarPerfil();

        mostrarMensajePerfil(
            archivoSeleccionado
                ? "Perfil y fotografía actualizados correctamente."
                : resultado.mensaje || "Perfil actualizado correctamente.",
            "exito"
        );

    } catch (error) {

        console.error(
            "Error al actualizar el perfil:",
            error
        );

        mostrarMensajePerfil(error.message);

    } finally {

        botonGuardar.disabled = false;
        botonGuardar.textContent = "Guardar cambios";
    }
});

// --------------------------------------------------
// RESTAURAR DATOS ORIGINALES
// --------------------------------------------------

btnCancelarPerfil.addEventListener("click", () => {
    if (!perfilActual) return;

    llenarFormulario(perfilActual);
    limpiarMensajePerfil();
});

// --------------------------------------------------
// ACTUALIZAR CONTRASEÑA
// --------------------------------------------------

formContrasena.addEventListener("submit", async event => {
    event.preventDefault();

    limpiarMensajeContrasena();

    const datos = {
        contrasenaActual: contrasenaActual.value,
        nuevaContrasena: nuevaContrasena.value,
        confirmarContrasena: confirmarContrasena.value
    };

    if (
        !datos.contrasenaActual ||
        !datos.nuevaContrasena ||
        !datos.confirmarContrasena
    ) {
        mostrarMensajeContrasena(
            "Completa todos los campos de contraseña."
        );

        return;
    }

    if (datos.nuevaContrasena.length < 8) {
        mostrarMensajeContrasena(
            "La nueva contraseña debe tener al menos 8 caracteres."
        );

        return;
    }

    if (datos.nuevaContrasena !== datos.confirmarContrasena) {
        mostrarMensajeContrasena(
            "La nueva contraseña y su confirmación no coinciden."
        );

        return;
    }

    const botonGuardar = formContrasena.querySelector(
        'button[type="submit"]'
    );

    botonGuardar.disabled = true;

    try {
        const resultado = await realizarPeticion(
            `${API_PERFIL}/contrasena`,
            {
                method: "PUT",
                body: JSON.stringify(datos)
            }
        );

        formContrasena.reset();

        mostrarMensajeContrasena(
            resultado.mensaje ||
            "Contraseña actualizada correctamente.",
            "exito"
        );

    } catch (error) {
        console.error("Error al actualizar contraseña:", error);

        mostrarMensajeContrasena(error.message);

    } finally {
        botonGuardar.disabled = false;
    }
});

// --------------------------------------------------
// INICIALIZACIÓN
// --------------------------------------------------

async function inicializarPerfil() {
    await cargarPerfil();
}

inicializarPerfil();