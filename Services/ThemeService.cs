using Microsoft.JSInterop;

namespace DatabaseViewer.Services;

public class ThemeService
{
    private readonly IJSRuntime _jsRuntime;
    private bool _isDarkMode = false;

    public event Action? OnThemeChanged;

    public ThemeService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public bool IsDarkMode => _isDarkMode;

    public async Task InitializeAsync()
    {
        try
        {
            var theme = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "theme");
            _isDarkMode = theme == "dark";
            await ApplyThemeAsync(_isDarkMode);
        }
        catch
        {
            // If localStorage is not available, use default (light mode)
            _isDarkMode = false;
        }
    }

    public async Task ToggleTheme()
    {
        _isDarkMode = !_isDarkMode;
        await ApplyThemeAsync(_isDarkMode);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "theme", _isDarkMode ? "dark" : "light");
        OnThemeChanged?.Invoke();
    }

    private async Task ApplyThemeAsync(bool isDark)
    {
        await _jsRuntime.InvokeVoidAsync("eval", 
            $"document.body.classList.{(isDark ? "add" : "remove")}('dark-mode')");
    }
}

