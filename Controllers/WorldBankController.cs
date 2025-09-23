using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace MyWebApiApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WorldBankController : ControllerBase
    {
        private readonly HttpClient _httpClient;

        public WorldBankController(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        [HttpGet("{countryCode}")]
        public async Task<IActionResult> GetWorldBankData(string countryCode)
        {
            // World Bank API URLs
            string populationUrl = $"http://api.worldbank.org/v2/country/{countryCode}/indicator/SP.POP.TOTL?format=json";
            string gdpUrl = $"http://api.worldbank.org/v2/country/{countryCode}/indicator/NY.GDP.MKTP.CD?format=json";

            // Fetch data
            var populationResponse =  _httpClient.GetFromJsonAsync<JsonElement[]>(populationUrl);
            var gdpResponse =  _httpClient.GetFromJsonAsync<JsonElement[]>(gdpUrl);



            await Task.WhenAll(populationResponse, gdpResponse);

            var populationResponsed = populationResponse.Result[1].EnumerateArray(); // records array
           var gdpResponsed = gdpResponse.Result[1].EnumerateArray();
            
            // Step 1: Store latest Population by year in dict
            var latestPopulation = new KeyValuePair<int, long>(0, 0); // year, value
            foreach (var record in populationResponsed)
            {
                if (record.TryGetProperty("value", out var val) && val.ValueKind == JsonValueKind.Number)
                {
                    int year = int.Parse(record.GetProperty("date").GetString()!);
                    long population = val.GetInt64();
                    if (year > latestPopulation.Key)
                        latestPopulation = new KeyValuePair<int, long>(year, population);
                }
            }

            // Step 2: Store latest GDP by year in dict
            var latestGDP = new KeyValuePair<int, decimal>(0, 0); // year, value
            foreach (var record in gdpResponsed)
            {
                if (record.TryGetProperty("value", out var val) && val.ValueKind == JsonValueKind.Number)
                {
                    int year = int.Parse(record.GetProperty("date").GetString()!);
                    decimal gdp = val.GetDecimal();
                    if (year > latestGDP.Key)
                        latestGDP = new KeyValuePair<int, decimal>(year, gdp);
                }
            }

             // Step 3: Pick the year to use (most recent year with both values)
            int finalYear = Math.Min(latestPopulation.Key, latestGDP.Key);

            var result = new
            {
                Country = countryCode,
                Year = finalYear,
                Population = latestPopulation.Key == finalYear ? latestPopulation.Value : (long?)null,
                GDP = latestGDP.Key == finalYear ? latestGDP.Value : (decimal?)null,
                GDPPerCapita = (latestPopulation.Key == finalYear && latestGDP.Key == finalYear && latestPopulation.Value > 0)
                    ? Math.Round(latestGDP.Value / latestPopulation.Value, 2)
                    : (decimal?)null
            };

            return Ok(result);
        }
    }
}