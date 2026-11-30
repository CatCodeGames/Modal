#nullable enable

using System;
using System.Collections.Generic;

namespace CatCode.Modals
{
    public sealed class ModalFactoryRegistry : IModalFactoryRegistry
    {
        private readonly Dictionary<Type, object> _factoriesByRequestType = new();

        public void Register<TRequest>(IModalFactory<TRequest> factory)
            where TRequest : IModalRequest
        {
            var requestType = typeof(TRequest);
            if (!_factoriesByRequestType.TryAdd(requestType, factory))
                throw new InvalidOperationException($"Factory for request '{requestType.Name}' is already registered.");
        }

        public IModalFactory<TRequest> Get<TRequest>()
            where TRequest : IModalRequest
        {
            var requestType = typeof(TRequest);
            if (!_factoriesByRequestType.TryGetValue(requestType, out var factory))
                throw new KeyNotFoundException($"Factory for request '{requestType.Name}' is not registered.");

            return (IModalFactory<TRequest>)factory;
        }
    }
}
