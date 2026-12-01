using BCVP.Net8.Model;
using Newtonsoft.Json;

namespace BCVP.Net8.Repository
{
    public class UserRepository : IUserRepository
    {
        public async Task<List<User>> Query()
        {
            await Task.CompletedTask;
            var onj = "[{\"Id\":1,\"Name\":\"John Doe\"}]";
            return JsonConvert.DeserializeObject<List<User>>(onj) ?? new List<User>();
        }
    }
}
