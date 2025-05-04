using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace Application.Api.Controllers
{
    [Route("api/ares")]
    [ApiController]
    public class ARESController(IConfiguration config) : ControllerBase
    {
        [HttpGet("{ico}")]
        public async Task<IActionResult> GetSubjectByICO(string ico)
        {
            if (string.IsNullOrWhiteSpace(ico) || ico.Length != 8)
                return BadRequest("Neplatné IČO.");

            using var httpClient = new HttpClient();
            string? baseUrl = config["AresURL"];
            if (string.IsNullOrWhiteSpace(baseUrl))
                return StatusCode(500, "Chybí konfigurace AresURL.");

            var url = $"{baseUrl}{ico}";

            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage response;

            //Request from a third-party
            try
            {
                response = await httpClient.GetAsync(url);
            }
            catch
            {
                return StatusCode(500, "Chyba při spojení s ARES API.");
            }

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, "ARES API vrátilo chybu.");

            var json = await response.Content.ReadAsStringAsync();
            return Content(json, "application/json");
        }
    }
}
