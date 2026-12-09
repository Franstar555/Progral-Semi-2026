"use strict";

const listaOportunidades = document.getElementById("listaOportunidades");
const resumenPerfil = document.getElementById("resumenPerfil");
const textoResultados = document.getElementById("textoResultados");
const btnActualizar = document.getElementById("btnActualizar");
const panelReglas = document.getElementById("reglasRecomendacion");

function escapar(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, caracter => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#039;" })[caracter]);
}

function fecha(valor) {
    if (!valor) return "Fecha no disponible";
    const partes = String(valor).substring(0, 10).split("-");
    return partes.length === 3 ? `${partes[2]}/${partes[1]}/${partes[0]}` : String(valor);
}

// Las reglas llegan del servidor (CoincidenciasController) para que la puntuación sea explicable.
function pintarReglas(reglas) {
    if (!panelReglas) return;

    if (!reglas.length) {
        panelReglas.hidden = true;
        return;
    }

    panelReglas.hidden = false;
    panelReglas.innerHTML = `
        <div>
            <h3>¿Cómo se calcula la afinidad?</h3>
            <p>Las recomendaciones son orientativas: no te asignan solicitudes ni comparten tus datos. La vinculación final entre una solicitud y una oferta la registra la administración.</p>
        </div>
        <ul>${reglas.map(regla => `
            <li><strong>${escapar(regla.codigo)}</strong><span>${escapar(regla.descripcion)}</span><em>${escapar(regla.puntos)}</em></li>`).join("")}
        </ul>`;
}

function enlaceOferta(item) {
    const parametros = new URLSearchParams();
    if (item.idCategoria) parametros.set("categoria", item.idCategoria);
    parametros.set("solicitud", item.titulo || "");
    return `/paginas/ofrecer-ayuda-ciudadano.html?${parametros.toString()}`;
}

function pintarOportunidades(datos) {
    const oportunidades = Array.isArray(datos.oportunidades) ? datos.oportunidades : [];
    const habilidades = datos.perfil?.habilidades || [];
    const departamento = datos.perfil?.departamento || "Departamento sin registrar";
    const analizadas = Number(datos.solicitudesAnalizadas || 0);
    const generales = oportunidades.length > 0 && oportunidades.every(item => item.esSugerenciaGeneral);

    pintarReglas(Array.isArray(datos.reglas) ? datos.reglas : []);

    resumenPerfil.innerHTML = `<strong>Tu perfil:</strong> ${escapar(departamento)} · <strong>Habilidades:</strong> ${habilidades.length ? habilidades.map(escapar).join(", ") : "Aún no has agregado habilidades"}`;

    if (!oportunidades.length) {
        textoResultados.textContent = `Se analizaron ${analizadas} solicitudes abiertas de otras personas.`;
        listaOportunidades.innerHTML = `<div class="op-vacio"><h3>No encontramos solicitudes abiertas</h3><p>Vuelve a consultar más tarde o revisa tu perfil para completar tus habilidades y departamento.</p></div>`;
        return;
    }

    const cantidad = oportunidades.length;
    const textoAnalizadas = `${analizadas} ${analizadas === 1 ? "solicitud abierta analizada" : "solicitudes abiertas analizadas"}`;

    textoResultados.textContent = generales
        ? `Ninguna solicitud abierta coincide todavía con tu perfil (${textoAnalizadas}). Te mostramos ${cantidad === 1 ? "la más reciente" : `las ${cantidad} más recientes`} como sugerencia general.`
        : `${cantidad} ${cantidad === 1 ? "recomendación ordenada" : "recomendaciones ordenadas"} por afinidad (${textoAnalizadas}).`;

    listaOportunidades.innerHTML = oportunidades.map(item => {
        const insignia = item.esSugerenciaGeneral
            ? '<span class="op-puntuacion op-general">Sugerencia general</span>'
            : `<span class="op-puntuacion" title="Puntos obtenidos según las reglas R1 a R4">Afinidad ${escapar(item.puntuacion)}/100</span>`;

        return `
        <article class="op-card${item.esSugerenciaGeneral ? " op-card-general" : ""}">
            <div class="op-card-cabecera">
                <div><h3>${escapar(item.titulo)}</h3><p class="op-categoria">${escapar(item.categoria)}</p></div>
                ${insignia}
            </div>
            <p class="op-descripcion">${escapar(item.descripcion)}</p>
            <div class="op-meta">
                <span>📍 ${escapar(item.departamento || "Sin departamento")}</span>
                <span>Prioridad: ${escapar(item.prioridad)}</span>
                <span>Estado: ${escapar(item.estado)}</span>
                <span>Publicada: ${fecha(item.fechaPublicacion)}</span>
            </div>
            <div class="op-razones"><strong>¿Por qué aparece?</strong><ul>${(item.razones || []).map(razon => `<li>${escapar(razon)}</li>`).join("")}</ul></div>
            <div class="op-card-acciones"><a class="op-btn-secundario" href="${escapar(enlaceOferta(item))}">Ofrecer ayuda en esta categoría</a></div>
        </article>`;
    }).join("");
}

async function cargarOportunidades() {
    btnActualizar.disabled = true;
    textoResultados.textContent = "Buscando coincidencias...";
    listaOportunidades.innerHTML = `<div class="op-cargando">Comparando tus habilidades y departamento con las solicitudes abiertas...</div>`;
    try {
        const respuesta = await fetch("/api/ciudadano/coincidencias", {
            credentials: "same-origin",
            cache: "no-store",
            headers: { Accept: "application/json" }
        });
        const tipo = respuesta.headers.get("content-type") || "";
        const datos = tipo.includes("application/json") ? await respuesta.json() : await respuesta.text();
        if (!respuesta.ok) {
            const mensaje = datos && typeof datos === "object" ? datos.mensaje || datos.title : datos;
            throw new Error(mensaje || "No se pudieron obtener las recomendaciones.");
        }
        pintarOportunidades(datos);
    } catch (error) {
        listaOportunidades.innerHTML = `<div class="op-error">${escapar(error.message)}. Inicia sesión nuevamente si tu sesión ha caducado.</div>`;
        textoResultados.textContent = "No fue posible cargar las recomendaciones.";
    } finally {
        btnActualizar.disabled = false;
    }
}

btnActualizar.addEventListener("click", cargarOportunidades);
cargarOportunidades();
