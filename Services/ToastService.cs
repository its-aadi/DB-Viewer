using Microsoft.AspNetCore.Components;

namespace DatabaseViewer.Services;

public class ToastService
{
    public event Action<ToastMessage>? OnShow;

    public void ShowError(string message, string? title = "Error")
    {
        Show(new ToastMessage
        {
            Type = ToastType.Error,
            Title = title ?? "Error",
            Message = message ?? string.Empty
        });
    }

    public void ShowSuccess(string message, string? title = "Success")
    {
        Show(new ToastMessage
        {
            Type = ToastType.Success,
            Title = title ?? "Success",
            Message = message ?? string.Empty
        });
    }

    public void ShowWarning(string message, string? title = "Warning")
    {
        Show(new ToastMessage
        {
            Type = ToastType.Warning,
            Title = title ?? "Warning",
            Message = message ?? string.Empty
        });
    }

    public void ShowInfo(string message, string? title = "Information")
    {
        Show(new ToastMessage
        {
            Type = ToastType.Info,
            Title = title ?? "Information",
            Message = message ?? string.Empty
        });
    }

    private void Show(ToastMessage message)
    {
        OnShow?.Invoke(message);
    }
}

public class ToastMessage
{
    public ToastType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int Duration { get; set; } = 5000; // milliseconds
}

public enum ToastType
{
    Success,
    Error,
    Warning,
    Info
}

