import { map, config } from './main.js'
import { apiRango, obtenerGraf } from './api.js'
import { actualizarSource, pintarPuntos, pintarBBox } from './mapa.js'
import { mostrarMedia, minMaxVelYValor } from './funciones.js'
export function eventosMapa() {
    //Se ejecuta cuando el mapa termina de cargar, coge los datos de hoy y los pinta en el mapa
    map.on('load', () => {
        //Cambiamos el cursor
        map.getCanvas().style.cursor = 'crosshair';
        //Añadimos el borde la ZBE como source
        map.addSource('ZBE', {
            type: 'geojson',
            data: {
                type: 'Feature',
                geometry: {
                    type: 'LineString',
                    coordinates: [
                        [-4.73165, 41.656425],
                        [-4.7318673, 41.655193],
                        [-4.732084, 41.65376],
                        [-4.7321, 41.653248],
                        [-4.7322154, 41.652866],
                        [-4.7322793, 41.652393],
                        [-4.7322664, 41.652058],
                        [-4.732432, 41.651463],
                        [-4.7324877, 41.650623],
                        [-4.732749, 41.649628],
                        [-4.7302794, 41.64923],
                        [-4.7300134, 41.64817],
                        [-4.7295957, 41.648293],
                        [-4.7284336, 41.64843],
                        [-4.728248, 41.648403],
                        [-4.725965, 41.64868],
                        [-4.725565, 41.64876],
                        [-4.7244506, 41.64883],
                        [-4.724218, 41.648495],
                        [-4.724108, 41.64853],
                        [-4.722329, 41.647896],
                        [-4.721985, 41.647602],
                        [-4.7220287, 41.64724],
                        [-4.72069, 41.647095],
                        [-4.7206435, 41.64772],
                        [-4.7206626, 41.648384],
                        [-4.7208066, 41.64949],
                        [-4.720887, 41.65047],
                        [-4.72031, 41.6506],
                        [-4.720456, 41.650814],
                        [-4.719987, 41.651077],
                        [-4.718625, 41.65196],
                        [-4.71829, 41.65228],
                        [-4.7178154, 41.654068],
                        [-4.718389, 41.654224],
                        [-4.7194204, 41.6546],
                        [-4.71952, 41.6547],
                        [-4.7201757, 41.65562],
                        [-4.720922, 41.65662],
                        [-4.7196326, 41.657223],
                        [-4.7216415, 41.657875],
                        [-4.722494, 41.658215],
                        [-4.7239103, 41.658546],
                        [-4.725022, 41.65882],
                        [-4.7251377, 41.658825],
                        [-4.725313, 41.658764],
                        [-4.7255926, 41.65745],
                        [-4.7256722, 41.65721],
                        [-4.725923, 41.65686],
                        [-4.726726, 41.657124],
                        [-4.7279115, 41.65711],
                        [-4.7293053, 41.656956],
                        [-4.731443, 41.656647],
                        [-4.73165, 41.656425]
                    ]
                }
            }
        });
        //Pintamos el borde de la ZBE
        map.addLayer({
            id: 'ZBE',
            type: 'line',
            source: 'ZBE',
            layout: {
                'line-join': 'round',
                'line-cap': 'round'
            },
            paint: {
                'line-color': '#0000ff',
                'line-width': 2
            }
        });
        // Obtenemos la fecha de hoy
        var hoy = new Date();
        const hoyFecha = hoy.toISOString().slice(0, 10);
        // Obtenemos los puntos del día de hoy
        apiRango(hoyFecha, hoyFecha)
        // Obtenemos las gráficas con los datos de hoy
        obtenerGraf(hoyFecha, hoyFecha);
    });
    // Handler de clic en cualquier lugar del mapa
    map.on('click', async (e) => {
        if (map.getLayer('puntos')) {
            const features = map.queryRenderedFeatures(e.point, {
                layers: ['puntos']
            });
            // Si clicó sobre un punto, no hacemos nada (el otro handler se encargará)
            if (features.length) return;
        }       
        // No se clico en un punto por lo que obtenemos las cords del sitio que clickamos
        const lng = e.lngLat.lng;
        const lat = e.lngLat.lat;
        // Tienes que estar en modo crear primero
        if (config.boolCrear) {
            // Comprobamos si creamos segmentos o POIs
            const modoDrop = document.getElementById("modoDrop")
            switch (modoDrop.value) {
                case "segmentos":
                    // Funcionamiento para los segmentos
                    clickSegmentos(lng, lat);
                    break;
                case "POIs":
                    // Funcionamiento para los POIs
                    clickPOIs(lng, lat);
                    break;
                default:
                    window.alert("How did we end up here?")
            }
        }
    });

    // Handler de hacer click especificamente en un punto
    // Se muestra un popup con los datos del punto clickado
    map.on('click', 'puntos', (e) => {
        // Obtenemos las coordenadas del punto donde se hizo click
        const feature = e.features[0];
        const coords = feature.geometry.coordinates.slice();
        // Obtenemos el valor medido y fecha del punto
        const valor = feature.properties.valor
        const dia = feature.properties.dia
        const hora = feature.properties.hora
        const vel = feature.properties.vel
        // Desplegamos el popup con lo datos del punto
        new mapboxgl.Popup()
            .setLngLat(coords)
            .setHTML(`<strong>Valor:</strong><br>${valor} ${config.unidad}<br><strong>Velocidad:</strong><br>${vel} km/h<br><strong>Fecha:</strong><br>${dia}<br><strong>Hora:</strong><br>${hora}`)
            .addTo(map);
    });
}
// Función que se usa cuando se quiere crear un POI y se indica/borra del mapa
function clickPOIs(lng, lat) {
    // Si no hay poi puesto
    if (config.poi === null) {
        // Lo ponemos en el mapa y en el config
        config.poi = new mapboxgl.Marker()
            .setLngLat([lng, lat])
            .addTo(map);
    }
    // Si hay poi puesto
    else {
        // Lo quitamos del mapa y del config
        config.poi.remove();
        config.poi = null;
        config.poi = new mapboxgl.Marker()
            .setLngLat([lng, lat])
            .addTo(map);
    }
}
// Función que se usa 
async function clickSegmentos(lng,lat) {
    // Obtenemos divs especificos
    const loader = document.getElementById("loader")
    const loaderback = document.getElementById("loaderback")
    // Mostramos el loader en pantalla mientras se hace el fecth de los puntos
    loader.style.display = "block";
    loaderback.style.display = "block";
    // Sacamos la bounding box de la calle 
    // Esperamos a que obtenerBoundingBox devuelva la bbox
    const bbox = await obtenerBoundingBox(lat, lng);
    if (!bbox) {
        alert("No se pudo obtener la bounding box de la calle.");
        loader.style.display = "none";
        loaderback.style.display = "none";
        return;
    }
    config.listaBBox.push(bbox);
    console.log(config.listaBBox)
    // Obtenemos el poligono de la última BBox
    const poligonoBBox = poligonoDeLaBBox(bbox);
    //Si es el primer filtro, no hay que combinar el geoFiltrado
    if (config.numFiltros === 0) {
        // Guardamos el JSON para futuros filtros
        config.geoJSONFiltrado = poligonoBBox;
        // Actualizamos la source con el nuevo mapa
        actualizarSource("BBox", poligonoBBox);
        pintarBBox();
        // Sumamos el numero de filtros
        config.numFiltros++;
    } else {
        // Si ya tenemos filtro hecho hay que juntar el filtro anterior con el nuevo
        const nuevoBBox = combinarGeoJSONs(config.geoJSONFiltrado, poligonoBBox)
        // Guardamos el filtro
        config.geoJSONFiltrado = nuevoBBox
        // Actualizamos el mapa con el nuevo filtro
        actualizarSource("BBox", nuevoBBox);
        pintarBBox();
        //Sumamos el numero de filtros
        config.numFiltros++;
    }
    // Quitamos el loader de la pantalla ya que pusimos el filtro
    loader.style.display = "none"
    loaderback.style.display = "none";
}
// función que obtiene la BBox de una calle haciendo una peticion a la api de OSM pasandole un punto geográfico 
async function obtenerBoundingBox(lat, lon) {
    // Query para la petición a Overpass
    const query = `[out:json];
                   way(around:20, ${lat}, ${lon})[highway];
                   out body;
                   >;
                   out skel qt;`;
    // Fetch con la petición
    try {
        const response = await fetch("https://overpass-api.de/api/interpreter", {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded"
            },
            body: "data=" + encodeURIComponent(query)
        });
        // Calculo de la BBox
        const data = await response.json();
        const bbox = calcularBBox(data);

        if (bbox) {
            return bbox;
        } else {
            console.warn("No se pudieron calcular coordenadas");
            return null;
        }
    } catch (err) {
        console.error("Error en la consulta Overpass:", err);
    }
}
// metodo que calcula la BBox a partir de una respuesta de la api Overpass
function calcularBBox(data) {
    const nodesMap = new Map();
    // Guardamos los nodos de la respuesta (puntos con lat y lon)
    data.elements.forEach(el => {
        if (el.type === "node") {
            nodesMap.set(el.id, { lat: el.lat, lon: el.lon });
        }
    });

    const lats = [];
    const lons = [];

    // Si hay elementos de tipo "way", los recorremos para sacar sus nodos
    data.elements.forEach(el => {
        if (el.type === "way") {
            el.nodes.forEach(nodeId => {
                const node = nodesMap.get(nodeId);
                if (node) {
                    lats.push(node.lat);
                    lons.push(node.lon);
                }
            });
        }
    });

    // Habiendo guardado todos los nodos la BBox se compone como la lon más al oeste, la lon más al este, la lat más al sur y la lat más al norte de entre todos los nodos
    if (lats.length && lons.length) {
        const bbox = [
            Math.min(...lons), // west (min lon)
            Math.min(...lats), // south (min lat)
            Math.max(...lons), // east (max lon)
            Math.max(...lats)  // north (max lat)
        ];
        return bbox;
    }

    // Si no hay datos suficientes
    return null;
}
// función que pasandole 2 geoJSON distintos combina los contenidos en 1
function combinarGeoJSONs(geojson1, geojson2) {
    return {
        type: "FeatureCollection",
        features: [...geojson1.features, ...geojson2.features]
    };
}
// función que filtra los puntos originales en el mapa y muestra solo los que se encuentren dentro de la bbox seleccionada
function poligonoDeLaBBox(bbox) {
    // Sacamos las coordenadas en especifico
    const [minLon, minLat, maxLon, maxLat] = bbox;
    // Creamos un geoJSON del poligono formado por las esquinas de la bbox
    const bboxPolygon = {
        "type": "Feature",
        "geometry": {
            "type": "Polygon",
            "coordinates": [[
                [minLon, minLat], // esquina inferior izquierda
                [maxLon, minLat], // esquina inferior derecha
                [maxLon, maxLat], // esquina superior derecha
                [minLon, maxLat], // esquina superior izquierda
                [minLon, minLat]  // cerramos el polígono volviendo al inicio
            ]]
        }
    };

    return {
        type: "FeatureCollection",
        features: [bboxPolygon]
    };
}