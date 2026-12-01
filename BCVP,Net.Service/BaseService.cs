using AutoMapper;
using BCVP.Net8.IService;
using BCVP.Net8.Repository.Base;

namespace BCVP_Net.Service
{
    public class BaseService<TEntity, TVo> : IBaseService<TEntity, TVo> where TEntity : class, new()
    {
        private readonly IBaseRepository<TEntity> _baseRepository;
        private readonly IMapper _mapper;

        public BaseService(IMapper mapper, IBaseRepository<TEntity> baseRepository)
        {
            _mapper = mapper;
            _baseRepository = baseRepository;
        }
        public async Task<List<TVo>> Query()
        {
            //var baseRepo = new BaseRepository<TEntity>();
            var entities = await _baseRepository.Query();
            var temp = _mapper.Map<List<TVo>>(entities);
            return temp;
        }
    }
}
