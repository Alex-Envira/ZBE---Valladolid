using MathNet;
using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using ScottPlot.Colormaps;
using System.ComponentModel;
using System.Linq;

namespace ApiDatos.Controllers
{
    [Route("api/[controller]/{tabla}")]
    [ApiController]
    public class DataController : ControllerBase
    {

        private readonly string connection;

        public DataController(IConfiguration configuration)
        {
            connection = configuration.GetConnectionString("DefaultConnection");
        }
        //Nombres de cada tablas
        private static readonly HashSet<string> TablasValidas = new()
        {
            "nivson", "p25", "p10", "no2"
        };
        //Validador de las tablas
        private bool EsTablaValida(string tabla)
        {
            return TablasValidas.Contains(tabla.ToLower());
        }
        //Calcula la distancia recorrida en una lista de puntos geograficos
        private double calcDistLista(List<double[]> puntos)
        {
            double distanciaTotal = 0.0;

            for (int i = 0; i < puntos.Count - 1; i++)
            {
                double lon1 = puntos[i][0];
                double lat1 = puntos[i][1];
                double lon2 = puntos[i+1][0];
                double lat2 = puntos[i+1][1];

                distanciaTotal += calcDistPuntos(lat1, lon1, lat2, lon2);
            }

            return distanciaTotal;
        }
        //Calcula la distancia entre 2 puntos geograficos
        private double calcDistPuntos(double lat1, double lng1, double lat2, double lng2)
        {
            const double R = 6371000.0; // Radio de la Tierra en metros

            // Convertir grados a radianes
            double radLat1 = lat1 * Math.PI / 180.0;
            double radLat2 = lat2 * Math.PI / 180.0;
            double deltaLat = (lat2 - lat1) * Math.PI / 180.0;
            double deltaLon = (lng2 - lng1) * Math.PI / 180.0;

            // Fórmula de Haversine
            double a = Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
                       Math.Cos(radLat1) * Math.Cos(radLat2) *
                       Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            double distancia = R * c;
            return distancia;

        }

        [HttpGet]
        public async Task<IActionResult> Get(string tabla,[FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVa, [FromQuery] int maxVa, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            //Validamos la tabla
            if (!EsTablaValida(tabla)) {  return BadRequest("Tabla no válida"); }
            // Lista para guardar los valores de la BD
            var features = new List<object>();

            // Constantes para crear la línea
            var lineCoordinates = new List<double[]>();
            double totalValor = 0;
            int count = 0;
            double promedio;

            // Constantes para ver qué ruta dibujar
            Dictionary<int, List<double[]>> diccionarioRutas = new Dictionary<int, List<double[]>>();
            var listaRutas = new List<int>();
            var listaDist = new List<double>();

            // Abrimos la conexión con la BD
            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta a ejecutar
            var sql = $@"SELECT lat, lon, value, route, time, vel
                        FROM {tabla}
                        WHERE time >= @inicio AND time < @fin AND flag = 1 
                        AND vel >= @minVe AND vel < @maxVe
                        AND value >= @minVa AND value < @maxVa
                        ORDER BY route, time";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("inicio", inicio.Date);
            cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
            cmd.Parameters.AddWithValue("minVe", minVe);
            cmd.Parameters.AddWithValue("maxVe", maxVe);
            cmd.Parameters.AddWithValue("minVa", minVa);
            cmd.Parameters.AddWithValue("maxVa", maxVa);

            using var reader = await cmd.ExecuteReaderAsync();

            // Leemos y guardamos cada fila de la BD como una medida separada
            while (await reader.ReadAsync())
            {
                double lat = reader.GetDouble(0);
                double lon = reader.GetDouble(1);
                double valor = reader.GetDouble(2);
                int ruta = reader.GetInt32(3);
                DateTime tiempo = reader.GetDateTime(4);
                string dia = tiempo.ToString("dd/MM/yyyy");
                string hora = tiempo.ToString("T");
                int vel = reader.GetInt32(5);

                // Punto
                features.Add(new
                {
                    type = "Feature",
                    geometry = new
                    {
                        type = "Point",
                        coordinates = new[] { lon, lat }
                    },
                    properties = new { valor, dia, hora, vel }
                });
                //Si la ruta no esta en la lista primera vez que la vemos
                if (!listaRutas.Contains(ruta))
                {
                    //La añadimos a la lista
                    listaRutas.Add(ruta);
                    //Creamos entrada en el diccionario con esa ruta
                    diccionarioRutas.Add(ruta, new List<double[]>());
                    //Sacamos la lista de coordenadas de esa ruta
                    lineCoordinates = diccionarioRutas[ruta];
                    //Añadimos el punto a esa lista
                    lineCoordinates.Add(new double[] { lon, lat });
                }
                //Si la ruta está en la lista es que ya la hemos visto antes
                else
                {
                    //Sacamos la lista de coordenadas de esa ruta
                    lineCoordinates = diccionarioRutas[ruta];
                    //Añadimos el punto a esa lista
                    lineCoordinates.Add(new double[] { lon, lat });
                }
                //Calculo de la media (se hace siempre)
                totalValor += valor;
                count++;
            }
            
            //Si se han recibido puntos
            if (count > 0){
                //Calcular promedio de la ruta
                promedio = Math.Round((double)totalValor / count, 3);
                //Calcular la distancia de cada ruta
                foreach (var item in listaRutas)
                {
                    lineCoordinates = diccionarioRutas[item];
                    listaDist.Add(calcDistLista(lineCoordinates));
                }
                //El indice con la distancia más alta coincide con el indice de esa ruta
                var Max = listaDist.Max();
                var IndexMax = listaDist.IndexOf(Max);
                var rutaMax = listaRutas[IndexMax];
                //Obtenemos la lista con los puntos de la ruta
                lineCoordinates = diccionarioRutas[rutaMax];
            }
            //Si no se han recibido puntos
            else { 
                promedio = 0;
                lineCoordinates = new List<double[]>();
            }

            // Línea final
            features.Add(new
            {
                type = "Feature",
                geometry = new
                {
                    type = "LineString",
                    coordinates = lineCoordinates
                },
                properties = new { valor = promedio }
            });
            //Geojson de respuesta
            var geojson = new
            {
                type = "FeatureCollection",
                features = features
            };

            return Ok(geojson);
        }

        [HttpGet("Max")]
        public async Task<IActionResult> GetMax(string tabla,[FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVa, [FromQuery] int maxVa, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            //Validamos la tabla
            if (!EsTablaValida(tabla)) { return BadRequest("Tabla no válida"); }

            var Max = new Medida();
            var Min = new Medida();

            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // === PRIMER COMANDO: MAX ===
            var sql_Max = $@"
            SELECT value, time, vel FROM {tabla}
            WHERE time BETWEEN @inicio AND @fin
            AND value = (
            SELECT MAX(value) FROM {tabla}
            WHERE time BETWEEN @inicio AND @fin
            AND vel >= @minVe AND vel < @maxVe
            AND value >= @minVa AND value < @maxVa
            )";

            using (var cmd = new NpgsqlCommand(sql_Max, conn))
            {
                cmd.Parameters.AddWithValue("inicio", inicio.Date);
                cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                cmd.Parameters.AddWithValue("minVe", minVe);
                cmd.Parameters.AddWithValue("maxVe", maxVe);
                cmd.Parameters.AddWithValue("minVa", minVa);
                cmd.Parameters.AddWithValue("maxVa", maxVa);

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    // Leemos el máximo y guardamos el dia con la hora
                    Max.valor = reader.GetDouble(0);
                    DateTime tiempo = reader.GetDateTime(1);
                    Max.Dia = tiempo.ToString("dd/MM/yyyy");
                    Max.Hora = tiempo.ToString("T");
                    Max.Vel = reader.GetInt32(2);
                }
            }

            // === SEGUNDO COMANDO: MIN ===
            var sql_Min = $@"
            SELECT value, time, vel FROM {tabla}
            WHERE time BETWEEN @inicio AND @fin
            AND value = (
            SELECT MIN(value) FROM {tabla}
            WHERE time BETWEEN @inicio AND @fin
            AND vel >= @minVe AND vel < @maxVe
            AND value >= @minVa AND value < @maxVa
            )";

            using (var cmd_Min = new NpgsqlCommand(sql_Min, conn))
            {
                cmd_Min.Parameters.AddWithValue("inicio", inicio.Date);
                cmd_Min.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                cmd_Min.Parameters.AddWithValue("minVe", minVe);
                cmd_Min.Parameters.AddWithValue("maxVe", maxVe);
                cmd_Min.Parameters.AddWithValue("minVa", minVa);
                cmd_Min.Parameters.AddWithValue("maxVa", maxVa);

                using var readerMin = await cmd_Min.ExecuteReaderAsync();
                if (await readerMin.ReadAsync())
                {
                    // Leemos el minimo y guardamos el dia con la hora
                    Min.valor = readerMin.GetDouble(0);
                    DateTime tiempo = readerMin.GetDateTime(1);
                    Min.Dia = tiempo.ToString("dd/MM/yyyy");
                    Min.Hora = tiempo.ToString("T");
                    Min.Vel = readerMin.GetInt32(2);
                }
            }
            // Mandamos el max y min como respuesta
            return Ok(new { Max, Min });
        }
    }
}
