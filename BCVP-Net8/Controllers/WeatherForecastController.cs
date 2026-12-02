using BCVP.Net8.IService;
using BCVP.Net8.Model;
using Microsoft.AspNetCore.Mvc;

namespace BCVP_Net8.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private readonly IBaseService<Role, RoleVo> _baseService;

        public WeatherForecastController(IBaseService<Role, RoleVo> baseService)
        {
            _baseService = baseService;
        }

        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        [HttpGet(Name = "GetWeatherForecast")]
        public async Task<object> Get()
        {
            //var UserService = new UserService();
            //var users = await UserService.Query();
            //return users;

            //var roleService = _baseService.Query();
            return await _baseService.Query();
        }
    }
}
