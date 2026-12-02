using AutoMapper;
using BCVP.Net8.Model;

namespace BCVP.Net8.Extension.ServiceExtensions
{
    public class CustomProfile : Profile
    {
        public CustomProfile()
        {
            CreateMap<Role, RoleVo>().ForMember(a => a.RoleNmae, o => o.MapFrom(d => d.Name));
            CreateMap<RoleVo, Role>().ForMember(a => a.Name, o => o.MapFrom(d => d.RoleNmae));
        }
    }
}
