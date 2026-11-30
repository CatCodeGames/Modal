#nullable enable

using System;
using CatCode.EventPrimitives;

namespace CatCode.Modals
{
    public abstract class ModalPresenter<TModel, TView> : IModalPresenter
        where TModel : class
        where TView : class, IModalView
    {
        private readonly EventValue<bool> _isBusy = new(false);
        private readonly EventValue<bool> _isCloseRequested = new(false);
        private bool _isInitialized;
        private bool _isDisposed;

        protected TModel Model { get; }
        protected TView View { get; }

        public bool IsActive { get; private set; }
        public IReadOnlyEventValue<bool> IsBusy => _isBusy;
        public IReadOnlyEventValue<bool> IsCloseRequested => _isCloseRequested;

        protected ModalPresenter(TModel model, TView view)
        {
            Model = model;
            View = view;
        }

        public void Initialize()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(GetType().Name);
            if (_isInitialized)
                throw new InvalidOperationException($"{GetType().Name} is already initialized.");

            _isInitialized = true;
            OnInit();
        }

        public void Activate()
        {
            if (_isDisposed || IsActive)
                return;
            if (!_isInitialized)
                throw new InvalidOperationException($"{GetType().Name} must be initialized before activation.");

            IsActive = true;
            OnActivate();
        }

        public void Deactivate()
        {
            if (!IsActive)
                return;

            IsActive = false;
            OnDeactivate();
        }

        public bool TryHandleBack()
        {
            if (_isDisposed || !IsActive || _isBusy.Value || _isCloseRequested.Value)
                return false;

            return OnBack();
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            try
            {
                Deactivate();
            }
            finally
            {
                if (_isInitialized)
                    OnDispose();

                _isBusy.Value = false;
            }
        }

        protected void SetBusy(bool isBusy)
        {
            if (_isDisposed)
                return;

            _isBusy.Value = isBusy;
        }

        protected void RequestClose()
        {
            if (_isDisposed || _isCloseRequested.Value)
                return;

            _isCloseRequested.Value = true;
        }

        /// <summary>
        /// <para>Bind model data to view.</para>
        /// <para>Привязка данных модели к View.</para>
        /// </summary>
        protected virtual void OnInit() { }

        /// <summary>
        /// <para>Subscribe to user input.</para>
        /// <para>Подписка на пользовательский ввод.</para>
        /// </summary>
        protected virtual void OnActivate() { }

        /// <summary>
        /// <para>Unsubscribe from user input.</para>
        /// <para>Отписка от пользовательского ввода.</para>
        /// </summary>
        protected virtual void OnDeactivate() { }

        /// <summary>
        /// <para>Unsubscribe from model and release resources.</para>
        /// <para>Отписка от модели и освобождение ресурсов.</para>
        /// </summary>
        protected virtual void OnDispose() { }

        /// <summary>
        /// <para>Handle Back request (Esc or outside click).</para>
        /// <para>Обработка «Назад» (Esc или клик вне окна).</para>
        /// </summary>
        protected virtual bool OnBack() => false;
    }
}
