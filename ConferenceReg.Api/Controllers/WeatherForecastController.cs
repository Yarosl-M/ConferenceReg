using Microsoft.AspNetCore.Mvc;

namespace ConferenceReg.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {

        [HttpGet(Name = "GetWeatherForecast")]
        public WeatherForecast Get()
        {
            return new(){ Text = "The weather… always sticks together."};
        }
    }
}
