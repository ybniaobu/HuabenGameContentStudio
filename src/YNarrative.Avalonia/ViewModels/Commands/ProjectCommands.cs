using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Services;

namespace YNarrative.Avalonia.ViewModels.Commands;

/// <summary>
/// 提供项目的新建、打开和关闭命令。
/// </summary>
public sealed partial class ProjectCommands
{
    private readonly IFilePicker _filePicker;
    
    private readonly ProjectSessionService _projectSessionService;
    private readonly ConsoleService _consoleService;

    public ProjectCommands(
        IFilePicker filePicker,
        ProjectSessionService projectSessionService,
        ConsoleService consoleService)
    {
        _filePicker = filePicker;
        _projectSessionService = projectSessionService;
        _consoleService = consoleService;
    }
    
    /// <summary>
    /// 选择新数据库路径并创建项目。
    /// </summary>
    /// <remarks>
    /// 用户取消文件选择时直接返回。创建成功或失败都会写入日志。
    /// </remarks>
    [RelayCommand]
    private async Task NewProject()
    {
        string? dbPath = await _filePicker.PickNewProjectDatabaseAsync();

        if (string.IsNullOrWhiteSpace(dbPath))
        {
            return; // 用户取消选择
        }

        try
        {
            _projectSessionService.CreateProject(dbPath);
            _consoleService.Info($"项目创建成功：{Path.GetFileName(dbPath)}");
        }
        catch (Exception e)
        {
            _consoleService.Error($"项目创建失败：{e.Message}");
        }
    }

    /// <summary>
    /// 选择现有项目数据库并打开项目。
    /// </summary>
    /// <remarks>
    /// 用户取消文件选择时直接返回。打开成功或失败都会写入日志。
    /// </remarks>
    [RelayCommand]
    private async Task OpenProject()
    {
        string? dbPath = await _filePicker.PickProjectDatabaseAsync();

        if (string.IsNullOrWhiteSpace(dbPath))
        {
            return; // 用户取消选择
        }

        try
        {
            _projectSessionService.OpenProject(dbPath);
            _consoleService.Info($"项目打开成功：{Path.GetFileName(dbPath)}");
        }
        catch (Exception e)
        {
            _consoleService.Error($"项目打开失败：{e}");
        }
    }

    /// <summary>
    /// 关闭当前打开的项目。
    /// </summary>
    [RelayCommand]
    private void CloseProject()
    {
        _projectSessionService.CloseProject();
        _consoleService.Info("项目已关闭");
    }
}
