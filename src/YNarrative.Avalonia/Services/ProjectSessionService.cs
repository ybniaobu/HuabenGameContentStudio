using System;
using System.IO;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 项目会话服务，复制项目的新建、打开、关闭，以及当前项目状态
/// </summary>
public sealed class ProjectSessionService
{
    // ================================================================================
    // 项目数据
    // ================================================================================
    
    public TableData<ProjectInfo> ProjectData { get; } = new(1);
    public KeyedTableData<ChapterInfo> ChapterData { get; } = new(3);
    public KeyedTableData<CharacterInfo> CharacterData { get; } = new(10);
    public KeyedTableData<SceneInfo> SceneData { get; } = new(50);
    public UidTableData<SceneLinkInfo> SceneLinkData { get; } = new(50);
    public KeyedTableData<LineInfo> LineData { get; } = new(500);
    public UidTableData<LineLinkInfo> LineLinkData { get; } = new(500);
    public TableData<EditorMetaInfo> EditorMetaData { get; } = new(1);
    
    // ================================================================================
    // 数据库访问组件
    // ================================================================================
    
    private readonly DatabaseFactory _dbFactory;
    
    private readonly ProjectRepository _projectRepository;
    private readonly ChapterRepository _chapterRepository;
    private readonly CharacterRepository _characterRepository;
    private readonly SceneRepository _sceneRepository;
    private readonly SceneLinkRepository _sceneLinkRepository;
    private readonly LineRepository _lineRepository;
    private readonly LineLinkRepository _lineLinkRepository;
    
    public ProjectSessionService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        
        _projectRepository = projectStorage.ProjectRepository;
        _chapterRepository = projectStorage.ChapterRepository;
        _characterRepository = projectStorage.CharacterRepository;
        _sceneRepository = projectStorage.SceneRepository;
        _sceneLinkRepository = projectStorage.SceneLinkRepository;
        _lineRepository = projectStorage.LineRepository;
        _lineLinkRepository = projectStorage.LineLinkRepository;
    }
    
    // ================================================================================
    // 打开、关闭项目事件
    // ================================================================================
    
    public bool IsProjectOpened { get; private set; } = false;
    
    public event Action? ProjectOpened;
    public event Action? ProjectClosed;
    
    private void NotifyOpenProject()
    {
        IsProjectOpened = true;
        ProjectOpened?.Invoke();
    }
    
    private void NotifyCloseProject()
    {
        IsProjectOpened = false;
        ProjectClosed?.Invoke();
    }
    
    // ================================================================================
    // 项目的创建、打开、关闭
    // ================================================================================
    
    /// <summary>
    /// 创建新项目数据库并初始化项目数据。
    /// </summary>
    /// <param name="databasePath">项目数据库文件路径</param>
    public void CreateProject(string databasePath)
    {
        // 如果数据库文件已存在，则删除它及相关的 WAL、SHM、journal 文件
        if (File.Exists(databasePath))
        {
            _dbFactory.DeleteDatabaseFiles(databasePath);
        }

        // 创建数据库文件并初始化模式对象
        using SqliteConnection connection = _dbFactory.OpenConnection(databasePath, SqliteOpenMode.ReadWriteCreate);
        _dbFactory.SetProjectDbPath(databasePath);
        _dbFactory.CreateSchema(connection);
        
        // 初始化项目数据
        ClearAllContexts();
        InitializeAllContexts(connection);
        
        // 通知事件发生
        NotifyOpenProject();
    }
    
    /// <summary>
    /// 打开现有项目数据库并加载项目数据。
    /// </summary>
    /// <param name="databasePath">项目数据库文件路径</param>
    /// <exception cref="InvalidOperationException">不是有效的项目数据库，或缺少 project 记录。</exception>
    public void OpenProject(string databasePath)
    {
        // 打开数据库连接并验证是否为项目数据库
        using SqliteConnection connection = _dbFactory.OpenConnection(databasePath, SqliteOpenMode.ReadWrite);
        _dbFactory.ValidateDatabase(connection);
        _dbFactory.SetProjectDbPath(databasePath);
        
        // 设置项目数据
        ClearAllContexts();
        LoadAllContexts(connection);
        
        // 通知事件发生
        NotifyOpenProject();
    }
    
    /// <summary>
    /// 关闭当前项目并清理项目会话。
    /// </summary>
    public void CloseProject()
    {
        // 关闭前优化数据库以减少碎片和提高查询性能
        _dbFactory.OptimizeDatabase();
        
        // 关闭数据库连接并重置项目数据库路径
        _dbFactory.SetProjectDbPath(null);
        
        // 通知事件发生
        NotifyCloseProject();
    }
    
    private void InitializeAllContexts(SqliteConnection connection)
    {
        _projectRepository.Initialize(connection, ProjectData);
    }
    
    private void LoadAllContexts(SqliteConnection connection)
    {
        _projectRepository.Load(connection, ProjectData);
        _chapterRepository.Load(connection, ChapterData);
        _characterRepository.Load(connection, CharacterData);
        _sceneRepository.Load(connection, SceneData);
        _sceneLinkRepository.Load(connection, SceneLinkData);
        _lineRepository.Load(connection, LineData);
        _lineLinkRepository.Load(connection, LineLinkData);
    }
    
    private void ClearAllContexts()
    {
        ProjectData.Clear();
        EditorMetaData.Clear();
        ChapterData.Clear();
        CharacterData.Clear();
        SceneData.Clear();
        SceneLinkData.Clear();
        LineData.Clear();
        LineLinkData.Clear();
    }
}