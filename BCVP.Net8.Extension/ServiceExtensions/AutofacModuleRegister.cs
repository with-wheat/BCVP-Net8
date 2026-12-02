using Autofac;
using Autofac.Extras.DynamicProxy;
using BCVP.Net8.Extension.ServiceExtensions;
using BCVP.Net8.IService;
using BCVP.Net8.Repository.Base;
using BCVP_Net.Service;

namespace BCVP.Net8.Extension.ServiceExtensions
{
    /// <summary>
    /// Autofac 依赖注入模块：统一注册仓储层与服务层，并为服务层开启 AOP 拦截。
    /// </summary>
    public class AutofacModuleRegister : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            // 0. 注册 AOP 拦截器：服务层接口代理统一经过 ServiceAOP 记录日志
            builder.RegisterType<ServiceAOP>()
                   .AsSelf()
                   .SingleInstance();

            // 1. 注册泛型仓储：BaseRepository<T> -> IBaseRepository<T>
            builder.RegisterGeneric(typeof(BaseRepository<>))
                   .As(typeof(IBaseRepository<>))
                   .InstancePerLifetimeScope();

            // 2. 注册泛型服务：BaseService<TEntity, TVo> -> IBaseService<TEntity, TVo>
            //    开启接口拦截，所有通过容器解析的 IBaseService<,> 都会被 ServiceAOP 代理
            builder.RegisterGeneric(typeof(BaseService<,>))
                   .As(typeof(IBaseService<,>))
                   .InstancePerLifetimeScope()
                   .EnableInterfaceInterceptors()
                   .InterceptedBy(typeof(ServiceAOP));

            // 3. 程序集扫描注册：UserRepository、UserService 等具体实现
            builder.RegisterAssemblyTypes(typeof(BaseRepository<>).Assembly)
                   .Where(t => t.IsClass
                               && !t.IsAbstract
                               && !t.IsGenericTypeDefinition
                               && t.Name.EndsWith("Repository"))
                   .AsImplementedInterfaces()
                   .InstancePerLifetimeScope();

            builder.RegisterAssemblyTypes(typeof(BaseService<,>).Assembly)
                   .Where(t => t.IsClass
                               && !t.IsAbstract
                               && !t.IsGenericTypeDefinition
                               && t.Name.EndsWith("Service"))
                   .AsImplementedInterfaces()
                   .InstancePerLifetimeScope()
                   .EnableInterfaceInterceptors()
                   .InterceptedBy(typeof(ServiceAOP));

            // 4. 注册控制器：Program 中替换为 ServiceBasedControllerActivator 后，
            //    控制器需要通过容器按具体类型解析，这里把 Controller 注册为自身
            builder.RegisterAssemblyTypes(System.Reflection.Assembly.Load("BCVP-Net8"))
                   .Where(t => t.IsClass
                               && !t.IsAbstract
                               && t.Name.EndsWith("Controller"))
                   .AsSelf()
                   .InstancePerLifetimeScope();
        }
    }
}
