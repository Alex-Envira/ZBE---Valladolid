import { map, config } from './main.js'
import { actualizarSource, pintarPuntos } from './mapa.js'
import { minMaxVelYValor } from './funciones.js'
import { mostrarMaxYMin } from './api.js'

// Función para guardar un Segmento
export function guardarSeg(nombre) {
    // Comprobamos que todas las BBox tengan 4 elementos y que haya al menos una BBox en la lista
    const isValid = config.listaBBox.every(
        box => Array.isArray(box) && box.length === 4 && box.every(n => typeof n === "number")
    );
    if (!isValid) {
        console.error("Error: Alguna bounding box está vacía o tiene valores inválidos.");
    } else {
        // POST al backend
        fetch(`${config.apiUrl}/api/segmento`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                nombre,
                listaBBox: config.listaBBox
            })
        })
        .then(res => {
            if (!res.ok) throw new Error("Error en la petición")
            return res.json();
        })
        .then(data => {
            console.log("Guardado exitosamente:", data);
        })
        .catch(err => {
            console.error("Error:", err);
        });
    }
}

export function getSeg(fechaInicio, fechaFin, nombre) {
    // Obtenemos div para el loader y la media
    const loader = document.getElementById("loader");
    const loaderback = document.getElementById("loaderback")
    // Sacamos lso valores para el filtro
    const [minVal, maxVal, minVel, maxVel] = minMaxVelYValor();
    if (minVal > maxVal || minVel > maxVel) {
        window.alert("Establezca un rango válido para el filtrado");
        return;
    }
    // Mostramos el loader en pantalla mientras se hace el fetch
    loader.style.display = "block";
    loaderback.style.display = "block";
    // Hacemos el fetch para obtener los puntos en el rango temporal
    fetch(`${config.apiUrl}/api/segmento/${config.tabla}?nombre=${nombre}&inicio=${fechaInicio}&fin=${fechaFin}&minVa=${minVal}&maxVa=${maxVal}&minVe=${minVel}&maxVe=${maxVel}`)
        .then(async res => {
            if (!res.ok) {
                if (res.status === 500) {
                    window.alert("No hay conexión con la base de datos.\nInténtelo más tarde.");
                }
                // Detener aquí para que no siga con el flujo normal
                throw new Error(`HTTP error ${res.status}`);
            }
            return res.json(); // solo si fue todo bien
        })
        .then(geojson => {
            // Guardamos el geoJSON para filtros posteriores y reseteamos el numero
            config.geoJSONOG = geojson;
            config.geoJSONFiltrado = null;
            config.numFiltros = 0;
            // Añadir la fuente al mapa
            actualizarSource('puntos', geojson);
            // Quitamos el loader ya que obtenimos puntos
            loader.style.display = "none";
            loaderback.style.display = "none";
            // Pintamos siempre los puntos
            pintarPuntos();
            // Centrar el mapa y hacer zoom
            map.flyTo({
                center: [-4.725022, 41.652911],
                zoom: 15.5,
                essential: true
            });
        })
        .catch(err => {
            console.error('Error al cargar puntos desde la API:', err);
            // Quitamos el loader ya que hubo un error durante el fetch
            loader.style.display = "none";
            loaderback.style.display = "none";
        });
    // Cambiamos el Max y Min según el segmento
    mostrarMaxYMin("Segmento", nombre, fechaInicio, fechaFin)
    // Obtenemos gráfica
    obtenerGrafSeg(nombre,fechaInicio,fechaFin)
}
// Función para borrar un Segmento
export async function deleteSeg(nombre) {
    try {
        const response = await fetch(
            `${config.apiUrl}/api/segmento?nombre=${nombre}`,
            {
                method: "DELETE"
            }
        );

        const data = await response.json();
        console.log(data);

        if (response.ok) {
            alert(data.message);
        } else {
            alert("Error: " + data.error);
        }
    } catch (err) {
        console.error("Error en fetch:", err);
    }
}

function obtenerGrafSeg(nombre, fechaInicio, fechaFin) {
    // Obtenemos los div donde se desplegan las gráficas
    const stack = document.getElementById("StackGraph")
    // Segundo fetch para obtener la gráfica de barras
    fetch(`${config.apiUrl}/api/GraficaSeg/${config.tabla}/Stack?nombre=${nombre}&inicio=${fechaInicio}&fin=${fechaFin}`)
        .then(res => res.json())
        .then(data => {
            // Si obtenemos info ponemos la imagen
            stack.src = data.imageBase64
        })
        .catch(err => {
            console.error('Error al obtener la gráfica con el acumulado:', err);
        });
}