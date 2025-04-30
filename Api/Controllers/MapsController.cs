using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class MapyController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public MapyController(IConfiguration configuration)
    {
        _configuration = configuration;
        _httpClient = new HttpClient();
    }

    #region Suggest

    [HttpGet("suggest")]
    public async Task<IActionResult> Suggest([FromQuery] string query)
    {
        var apiKey = _configuration["MapyCzApiKey"];
        var url = $"https://api.mapy.cz/v1/suggest?lang=cs&apikey={apiKey}&query={Uri.EscapeDataString(query)}&limit=5&type=regional.address&locality=Zlínský kraj";
        var response = await _httpClient.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();
        return Content(content, "application/json");
    }

    #endregion

    #region Geocode

    [HttpGet("geocode")]
    public async Task<IActionResult> Geocode([FromQuery] string address)
    {
        var apiKey = _configuration["MapyCzApiKey"];
        var url = $"https://api.mapy.cz/v1/geocode?lang=cs&apikey={apiKey}&query={Uri.EscapeDataString(address)}";
        var response = await _httpClient.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();
        return Content(content, "application/json");
    }

    #endregion
}
