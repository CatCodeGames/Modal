#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;

namespace CatCode.Modals
{
    public interface IModalFactory<in TRequest>
        where TRequest : IModalRequest
    {
        /// <summary>
        /// <para>Rents a modal instance; cleanup is packed into <see cref="IModalInstance.Dispose"/> and runs on failure or cancellation.</para>
        /// <para>Создаёт экземпляр окна; освобождение ресурсов выполняется в <see cref="IModalInstance.Dispose"/>, а также при ошибке или отмене.</para>
        /// </summary>
        UniTask<IModalInstance> RentAsync(TRequest request, CancellationToken ct);
    }
}
