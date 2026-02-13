using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DatabaseViewer.Services;

public class AppStateService
{
    private bool _isLoading = false;
    private List<string>? _tables;
    private string? _selectedTable;
    private bool _sidebarCollapsed = true;
    private bool _sidebarMobileOpen = false;

    public event Action? OnLoadingChanged;
    public event Action? OnTablesChanged;
    public event Action? OnSelectedTableChanged;
    public event Action? OnSidebarStateChanged;
    public event Action? OnSidebarMobileStateChanged;

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading != value)
            {
                _isLoading = value;
                OnLoadingChanged?.Invoke();
            }
        }
    }

    public List<string>? Tables
    {
        get => _tables;
        set
        {
            _tables = value;
            OnTablesChanged?.Invoke();
        }
    }

    public string? SelectedTable
    {
        get => _selectedTable;
        set
        {
            _selectedTable = value;
            OnSelectedTableChanged?.Invoke();
        }
    }

    public bool SidebarCollapsed
    {
        get => _sidebarCollapsed;
        set
        {
            if (_sidebarCollapsed != value)
            {
                _sidebarCollapsed = value;
                OnSidebarStateChanged?.Invoke();
            }
        }
    }

    public bool SidebarMobileOpen
    {
        get => _sidebarMobileOpen;
        set
        {
            if (_sidebarMobileOpen != value)
            {
                _sidebarMobileOpen = value;
                OnSidebarMobileStateChanged?.Invoke();
            }
        }
    }

    public void ClearState()
    {
        Tables = null;
        SelectedTable = null;
    }
}

