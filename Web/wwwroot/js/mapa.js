import { map,config} from './main.js'
// Función que crea una source o la actualiza en función de si ya existe o no
export function actualizarSource(nombre, datos) {
    // Si la source ya existe actualizamos los datos a los nuevos
    if (map.getSource(nombre)) {
        map.getSource(nombre).setData(datos);
        console.log("Se ha actualizado la source")
    } else {
        // Si no existe se crea la source
        map.addSource(nombre, {
            type: 'geojson',
            data: datos
        });
        console.log("Se ha creado la source")
    }
}
// Función que pinta los puntos que haya en la source puntos
export function pintarPuntos() {
    //Si existe la capa puntos, se elimina
    if (map.getLayer('puntos')) {
        map.removeLayer('puntos');
        console.log("Borramos la capa de puntos anterior")
    }
    // Añadir una capa de círculos
    map.addLayer({
        //nombre de la capa y de que source coje los valores
        id: 'puntos',
        type: 'circle',
        source: 'puntos',
        filter: ['==', '$type', 'Point'],
        paint: {
            //Tamaño de los puntos, tiene una escala linear respecto al nivel del zoom
            'circle-radius': [
                'interpolate',
                ['linear'],
                //zoom -> px
                ['zoom'],
                10, 1,
                15, 3,
                18, 7
            ],
            //Escala de colores de los puntos
            'circle-color': [
                'case',//Colores siguiendo ICA
                ['<', ['get', 'valor'], config.limites[0]], '#00FFFF',   //buena
                ['<', ['get', 'valor'], config.limites[1]], '#00B150',   //razonablemente buena
                ['<', ['get', 'valor'], config.limites[2]], '#FFCD00',   //regular
                ['<', ['get', 'valor'], config.limites[3]], '#FF3200',   //desfavorable
                ['<', ['get', 'valor'], config.limites[4]], '#9B0000',   //muy desfavorable
                '#9B00FF'                                                //extremadamente desfavorable
            ]
        }
    });
    console.log("capa de puntos pintada")
    // Quitamos los anteriores en caso de redibujado
    map.off('mouseenter', 'puntos');
    map.off('mouseleave', 'puntos');
    // Cambiar cursor al pasar sobre puntos
    map.on('mouseenter', 'puntos', () => {
        map.getCanvas().style.cursor = 'pointer';
    });
    map.on('mouseleave', 'puntos', () => {
        map.getCanvas().style.cursor = 'crosshair';
    });
}
// Función que pinta la capa con la información de la linea
export function pintarLineas() {
    //Si existe la capa linea, se elimina
    if (map.getLayer('linea')) {
        map.removeLayer('linea')
        console.log("Borramos capa de linea anterior")
    }
    //Añadimos la capa linea
    map.addLayer({
        id: 'linea',
        type: 'line',
        source: 'puntos',
        filter: ['==', '$type', 'LineString'],
        paint: {
            'line-color': [
                'case',//Colores siguiendo ICA
                ['<', ['get', 'valor'], config.limites[0]], '#00FFFF',   //buena
                ['<', ['get', 'valor'], config.limites[1]], '#00B150',   //razonablemente buena
                ['<', ['get', 'valor'], config.limites[2]], '#FFCD00',   //regular
                ['<', ['get', 'valor'], config.limites[3]], '#FF3200',   //desfavorable
                ['<', ['get', 'valor'], config.limites[4]], '#9B0000',   //muy desfavorable
                '#9B00FF'                                                //extremadamente desfavorable
            ]
            ,
            'line-width': [
                'interpolate',
                ['linear'],
                //zoom -> px
                ['zoom'],
                10, 1,
                15, 2,
                18, 4,
            ]
        }
    });
}

export function pintarBBox() {
    //Si existe la capa linea, se elimina
    if (map.getLayer('BBox')) {
        map.removeLayer('BBox')
        console.log("Borramos capa de BBox anterior")
    }
    // Añádimos la capa de las bbox
    map.addLayer({
        id: 'BBox',
        type: 'line',
        source: 'BBox',
        filter: ['==', '$type', 'Polygon'],
        paint: {
            'line-color': '#00FFFF',
            'line-width': [
                'interpolate',
                ['linear'],
                //zoom -> px
                ['zoom'],
                10, 1,
                15, 2,
                18, 4,
            ]
        }
    })
}

export function limpiarMapa() {
    if (map.getLayer('BBox')){
        map.removeLayer('BBox')
        config.listaBBox = [];
        config.geoJSONFiltrado = null;
        config.numFiltros = 0;
    }
    if (config.poi != null) {
        config.poi.remove();
        config.poi = null;
    }
    if (map.getLayer('puntos')) {
        map.removeLayer('puntos')
    }
}