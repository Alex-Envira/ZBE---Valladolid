import { map, config } from './main.js'
import { actualizarSource, pintarLineas, pintarPuntos } from './mapa.js'
import { mostrarMedia, minMaxVelYValor } from './funciones.js'
import { mostrarMaxYMin, obtenerGraf } from './api.js'
// función para obtener los puntos de un POI
export function getPOI(fechaInicio, fechaFin, nombre) {
    // Obtenemos div para el loader y la media
    const loader = document.getElementById("loader");
    const loaderback = document.getElementById("loaderback")
    const checkRuta = document.getElementById("checkMediaRuta")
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
    fetch(`${config.apiUrl}/api/POI/${config.tabla}?nombre=${nombre}&inicio=${fechaInicio}&fin=${fechaFin}&minVa=${minVal}&maxVa=${maxVal}&minVe=${minVel}&maxVe=${maxVel}`)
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
    // Buscamos el Max y Min de esos puntos
    mostrarMaxYMin("Poi", nombre, fechaInicio, fechaFin)
    // Obtenemos gráfica
    obtenerGrafPOI(nombre, fechaInicio, fechaFin)
}
// Función para guardar un marcador
export function guardarPOI(nombre)
{
    // Comprobamos si hay un marcador puesto
    if (config.poi) {
        // Obtenemos las coordenadas
        const coords = config.poi.getLngLat();
        fetch(`${config.apiUrl}/api/POI`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                // Mandamos en el body (nombre y coordenadas)
                nombre,
                lat: coords.lat,
                lon: coords.lng
            })
        })
        .then(res => {
            if (!res.ok) throw new Error("Error en la petición");
            return res.json();
        })
        .then(data => {
            console.log("Guardado exitosamente:", data);
        })
        .catch(err => {
            console.error("Error:", err);
        });
    }
    else {
        // Indicamos que no hay marcador
        console.error("Error: No hay marcador para guardar")
    }
}
// Función para borrar un marcador
export async function deletePOI(nombre) {
    try {
        // Mandamos la petición para borrar
        const response = await fetch(
            `${config.apiUrl}/api/POI?nombre=${nombre}`,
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

function obtenerGrafPOI(nombre, fechaInicio, fechaFin) {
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