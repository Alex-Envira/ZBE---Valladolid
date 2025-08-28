using MathNet.Numerics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using SkiaSharp;
using System.Text.Json;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace ApiDatos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CsvController : ControllerBase
    {
        private readonly string connection;

        public CsvController(IConfiguration configuration)
        {
            connection = configuration.GetConnectionString("DefaultConnection");
        }
        [HttpGet("puntos")]
        public async Task<IActionResult> GetCsvPuntos([FromQuery] string nombre, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            List<string> lineas = new List<string>
            {
                  "\"tiempo\",\"lat\",\"lon\",\"ruta\",\"vel\",\"P10\",\"P2.5\",\"NO2\",\"NivSon\""
            };

            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            var sql = @"SELECT p10.time, p10.lat, p10.lon, p10.route,
                        p10.value AS valor_p10,
                        p25.value AS valor_p25,
                        no2.value AS valor_no2,
                        nivson.value AS valor_nivson,
                        p10.vel
                        FROM p10
                        JOIN p25 ON p10.time = p25.time AND p10.lat = p25.lat AND p10.lon = p25.lon
                        JOIN no2 ON p10.time = no2.time AND p10.lat = no2.lat AND p10.lon = no2.lon
                        JOIN nivson ON p10.time = nivson.time AND p10.lat = nivson.lat AND p10.lon = nivson.lon
                        WHERE p10.time BETWEEN @fechaInicio AND @fechaFin
                        AND p10.vel >= @minVe AND p10.vel < @maxVe
                        ORDER BY p10.route, p10.time";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@fechaInicio", inicio);
            cmd.Parameters.AddWithValue("@fechaFin", fin.Date.AddDays(1));
            cmd.Parameters.AddWithValue("@minVe", minVe);
            cmd.Parameters.AddWithValue("@maxVe", maxVe);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                DateTime fecha = reader.GetDateTime(0);
                string tiempo = fecha.ToString("dd/MM/yyyy HH:mm");
                string lat = reader.GetDouble(1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string lon = reader.GetDouble(2).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string ruta = reader.GetInt32(3).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string p10 = reader.GetDouble(4).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string p25 = reader.GetDouble(5).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string no2 = reader.GetDouble(6).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string nivson = reader.GetDouble(7).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string vel = reader.GetInt32(8).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string[] linea = { tiempo, lat, lon, ruta, vel, p10, p25, no2, nivson };
                lineas.Add(string.Join(",", linea));
            }
            string contenidoCsv = string.Join("\n", lineas);
            var bytes = System.Text.Encoding.UTF8.GetBytes(contenidoCsv);
            var stream = new MemoryStream(bytes);
            return File(stream, "text/csv", "mediciones.csv");
        }
        // Método para descargar el csv de un segmento
        [HttpGet("segmentos")]
        public async Task<IActionResult> GetCsvSegmentos([FromQuery] string nombre, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            // Cabecera del CSV
            List<string> lineas = new List<string>
            {
                  "\"tiempo\",\"lat\",\"lon\",\"ruta\",\"vel\",\"P10\",\"P2.5\",\"NO2\",\"NivSon\""
            };
            // Array con las BBox
            double[][] listaBBox = Array.Empty<double[]>();
            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta para obtener la lista
            var sql_lista = @"SELECT bounding_boxes FROM segmentos
                              WHERE nombre = @nom";

            using (var cmd_lista = new NpgsqlCommand(sql_lista, conn))
            {
                cmd_lista.Parameters.AddWithValue("nom", nombre);
                using var reader_lista = await cmd_lista.ExecuteReaderAsync();
                // Leemos las coordenadas del marcador
                while (await reader_lista.ReadAsync())
                {
                    if (!reader_lista.IsDBNull(0))
                    {
                        var doc = reader_lista.GetFieldValue<JsonDocument>(0);
                        listaBBox = doc.RootElement.Deserialize<double[][]>();
                    }
                }
            }
            // Consulta para obtener los puntos
            var sql = @"SELECT p10.time, p10.lat, p10.lon, p10.route,
                        p10.value AS valor_p10,
                        p25.value AS valor_p25,
                        no2.value AS valor_no2,
                        nivson.value AS valor_nivson,
                        p10.vel
                        FROM p10
                        JOIN p25 ON p10.time = p25.time AND p10.lat = p25.lat AND p10.lon = p25.lon
                        JOIN no2 ON p10.time = no2.time AND p10.lat = no2.lat AND p10.lon = no2.lon
                        JOIN nivson ON p10.time = nivson.time AND p10.lat = nivson.lat AND p10.lon = nivson.lon
                        WHERE p10.time BETWEEN @fechaInicio AND @fechaFin
                        AND p10.lat >= @minLat AND p10.lat <= @maxLat
                        AND p10.lon >= @minLon AND p10.lon <= @maxLon
                        AND p10.vel >= @minVe AND p10.vel < @maxVe
                        ORDER BY p10.route, p10.time";
            // Bucle for para obtener los puntos de cada BBox
            for (int i = 0; i < listaBBox.Length; i++)
            {
                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@fechaInicio", inicio);
                cmd.Parameters.AddWithValue("@fechaFin", fin.Date.AddDays(1));
                cmd.Parameters.AddWithValue("minLat", listaBBox[i][1]);
                cmd.Parameters.AddWithValue("maxLat", listaBBox[i][3]);
                cmd.Parameters.AddWithValue("minLon", listaBBox[i][0]);
                cmd.Parameters.AddWithValue("maxLon", listaBBox[i][2]);
                cmd.Parameters.AddWithValue("@minVe", minVe);
                cmd.Parameters.AddWithValue("@maxVe", maxVe);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    DateTime fecha = reader.GetDateTime(0);
                    string tiempo = fecha.ToString("dd/MM/yyyy HH:mm");
                    string lat = reader.GetDouble(1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string lon = reader.GetDouble(2).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string ruta = reader.GetInt32(3).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string p10 = reader.GetDouble(4).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string p25 = reader.GetDouble(5).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string no2 = reader.GetDouble(6).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string nivson = reader.GetDouble(7).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string vel = reader.GetInt32(8).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string[] linea = { tiempo, lat, lon, ruta, vel, p10, p25, no2, nivson };
                    lineas.Add(string.Join(",", linea));
                }
            }
            
            string contenidoCsv = string.Join("\n", lineas);
            var bytes = System.Text.Encoding.UTF8.GetBytes(contenidoCsv);
            var stream = new MemoryStream(bytes);
            return File(stream, "text/csv", "mediciones.csv");
        }
        // Método para obtener el CSV de un POI
        [HttpGet("pois")]
        public async Task<IActionResult> GetCsvPoi([FromQuery] string nombre, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            List<string> lineas = new List<string>
            {
                  "\"tiempo\",\"lat\",\"lon\",\"ruta\",\"vel\",\"P10\",\"P2.5\",\"NO2\",\"NivSon\""
            };
            // Variables para las coordenadas
            double lati = 0;
            double lng = 0;

            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta para las coords
            var sql_coords = @"Select lat, lon
                                FROM pois
                                WHERE nombre = @nom";
            using (var cmd_coords = new NpgsqlCommand(sql_coords, conn))
            {
                cmd_coords.Parameters.AddWithValue("nom", nombre);
                using var reader_coords = await cmd_coords.ExecuteReaderAsync();
                // Leemos las coordenadas del marcador
                while (await reader_coords.ReadAsync())
                {
                    lati = reader_coords.GetDouble(0);
                    lng = reader_coords.GetDouble(1);
                }
            }
            // Consulta para obtener los puntos del marcador
            var sql = @"SELECT p10.time, p10.lat, p10.lon, p10.route,
                        p10.value AS valor_p10,
                        p25.value AS valor_p25,
                        no2.value AS valor_no2,
                        nivson.value AS valor_nivson,
                        p10.vel
                        FROM p10
                        JOIN p25 ON p10.time = p25.time AND p10.lat = p25.lat AND p10.lon = p25.lon
                        JOIN no2 ON p10.time = no2.time AND p10.lat = no2.lat AND p10.lon = no2.lon
                        JOIN nivson ON p10.time = nivson.time AND p10.lat = nivson.lat AND p10.lon = nivson.lon
                        WHERE 6371000 * acos(
                        cos(radians(@lat)) * cos(radians(p10.lat)) *
                        cos(radians(p10.lon) - radians(@lng)) +
                        sin(radians(@lat)) * sin(radians(p10.lat))
                        ) < 20 
                        AND p10.time BETWEEN @fechaInicio AND @fechaFin
                        AND p10.vel >= @minVe AND p10.vel < @maxVe
                        ORDER BY p10.route, p10.time";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("lat", lati);
            cmd.Parameters.AddWithValue("lng", lng);
            cmd.Parameters.AddWithValue("@fechaInicio", inicio);
            cmd.Parameters.AddWithValue("@fechaFin", fin.Date.AddDays(1));
            cmd.Parameters.AddWithValue("@minVe", minVe);
            cmd.Parameters.AddWithValue("@maxVe", maxVe);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                DateTime fecha = reader.GetDateTime(0);
                string tiempo = fecha.ToString("dd/MM/yyyy HH:mm");
                string lat = reader.GetDouble(1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string lon = reader.GetDouble(2).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string ruta = reader.GetInt32(3).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string p10 = reader.GetDouble(4).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string p25 = reader.GetDouble(5).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string no2 = reader.GetDouble(6).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string nivson = reader.GetDouble(7).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string vel = reader.GetInt32(8).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string[] linea = { tiempo, lat, lon, ruta, vel, p10, p25, no2, nivson };
                lineas.Add(string.Join(",", linea));
            }
            string contenidoCsv = string.Join("\n", lineas);
            var bytes = System.Text.Encoding.UTF8.GetBytes(contenidoCsv);
            var stream = new MemoryStream(bytes);
            return File(stream, "text/csv", "mediciones.csv");
        }
    }
}
