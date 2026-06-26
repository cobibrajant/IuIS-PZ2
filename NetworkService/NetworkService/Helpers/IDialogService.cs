using System;

namespace NetworkService.Helpers
{
    public interface IDialogService
    {
        void ShowToast(string title, string message, ToastType type);

        void RequestConfirmation(string message, Action onConfirmed);
    }
}
