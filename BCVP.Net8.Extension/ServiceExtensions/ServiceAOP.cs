using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Castle.DynamicProxy;
using Microsoft.Extensions.Logging;

namespace BCVP.Net8.Extension.ServiceExtensions
{
    /// <summary>
    /// 服务层 AOP 拦截器：统一记录方法入参、执行耗时、返回值与异常。
    /// 通过 Castle DynamicProxy 对接口代理生效，方法本身无需侵入。
    /// </summary>
    public class ServiceAOP : IInterceptor
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = false,
            // 避免中文参数值被转义成 \uXXXX，便于排查日志
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private const int MaxLogLength = 2000;

        private readonly ILogger<ServiceAOP> _logger;

        public ServiceAOP(ILogger<ServiceAOP> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// 拦截目标方法：Proceed 前记录入参，结束后记录耗时与返回值，异常时记录错误并原样抛出。
        /// </summary>
        public void Intercept(IInvocation invocation)
        {
            ArgumentNullException.ThrowIfNull(invocation);

            var method = invocation.Method;
            var methodName = FormatMethodName(method);
            var arguments = FormatArguments(invocation);

            _logger.LogInformation("开始执行 {Method}，参数：{Arguments}", methodName, arguments);

            var stopwatch = Stopwatch.StartNew();

            try
            {
                invocation.Proceed();

                // 异步方法（Task / Task<T>）：同步部分已经返回，等任务真正结束再记录结果
                if (invocation.ReturnValue is Task task)
                {
                    LogWhenTaskCompletes(task, methodName, stopwatch);
                    return;
                }

                stopwatch.Stop();
                _logger.LogInformation(
                    "执行完成 {Method}，耗时 {ElapsedMilliseconds} ms，返回值：{ReturnValue}",
                    methodName,
                    stopwatch.ElapsedMilliseconds,
                    FormatValue(invocation.ReturnValue));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "执行失败 {Method}，耗时 {ElapsedMilliseconds} ms，参数：{Arguments}",
                    methodName,
                    stopwatch.ElapsedMilliseconds,
                    arguments);
                // 只记录，不吞异常，保持原有调用链行为
                throw;
            }
        }

        /// <summary>
        /// 为异步方法挂接续体：成功、取消、失败分别记录日志。
        /// </summary>
        private void LogWhenTaskCompletes(Task task, string methodName, Stopwatch stopwatch)
        {
            task.ContinueWith(
                completed =>
                {
                    stopwatch.Stop();

                    if (completed.IsFaulted)
                    {
                        var exception = completed.Exception?.GetBaseException() ?? completed.Exception;
                        _logger.LogError(
                            exception,
                            "执行失败 {Method}，耗时 {ElapsedMilliseconds} ms",
                            methodName,
                            stopwatch.ElapsedMilliseconds);
                    }
                    else if (completed.IsCanceled)
                    {
                        _logger.LogWarning(
                            "执行取消 {Method}，耗时 {ElapsedMilliseconds} ms",
                            methodName,
                            stopwatch.ElapsedMilliseconds);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "执行完成 {Method}，耗时 {ElapsedMilliseconds} ms",
                            methodName,
                            stopwatch.ElapsedMilliseconds);
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        /// <summary>
        /// 生成可读的方法名，例如 BCVP.Net8.IService.IBaseService&lt;Role, RoleVo&gt;.Query。
        /// 默认的 FullName 会带上程序集版本等冗余信息。
        /// </summary>
        private static string FormatMethodName(MethodInfo method)
        {
            return $"{FormatTypeName(method.DeclaringType)}.{method.Name}";
        }

        private static string FormatTypeName(Type? type)
        {
            if (type is null)
            {
                return "<unknown>";
            }

            var name = type.FullName ?? type.Name;
            var genericMarker = name.IndexOf('`');
            if (genericMarker >= 0)
            {
                name = name[..genericMarker];
            }

            if (!type.IsGenericType)
            {
                return name;
            }

            var arguments = type.GetGenericArguments().Select(FormatTypeName);
            return $"{name}<{string.Join(", ", arguments)}>";
        }

        /// <summary>
        /// 拼装 "参数名=值" 形式的参数串。
        /// </summary>
        private static string FormatArguments(IInvocation invocation)
        {
            var arguments = invocation.Arguments;
            if (arguments is null || arguments.Length == 0)
            {
                return "无";
            }

            var parameters = invocation.Method.GetParameters();
            var parts = new string[arguments.Length];

            for (var i = 0; i < arguments.Length; i++)
            {
                var name = i < parameters.Length ? parameters[i].Name : $"arg{i}";
                parts[i] = $"{name}={FormatValue(arguments[i])}";
            }

            return Truncate(string.Join(", ", parts));
        }

        /// <summary>
        /// 安全地把任意对象转成便于阅读的字符串：序列化失败时退回 ToString。
        /// </summary>
        private static string FormatValue(object? value)
        {
            if (value is null)
            {
                return "null";
            }

            try
            {
                var json = JsonSerializer.Serialize(value, value.GetType(), JsonOptions);
                return Truncate(json);
            }
            catch
            {
                // 存在循环引用、流对象等无法序列化的参数时，不能因为写日志而影响业务
                try
                {
                    return Truncate(value.ToString() ?? value.GetType().Name);
                }
                catch
                {
                    return $"<{value.GetType().Name} 无法格式化>";
                }
            }
        }

        private static string Truncate(string text)
        {
            return text.Length <= MaxLogLength
                ? text
                : string.Concat(text.AsSpan(0, MaxLogLength), "...(已截断)");
        }
    }
}
