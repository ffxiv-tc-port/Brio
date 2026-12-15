using Brio.Files;
using Brio.Game.GPose;
using Brio.Game.Scene;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using MessagePack;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Brio.Game.Core;

[MessagePackObject]
public record class Project
{
    [Key(0)] public int Version { get; set; } = 1;

    [Key(1)] public required string Name { get; set; }
    [Key(2)] public string? Description { get; set; }

    [Key(3)] public required string Path { get; set; }
    [Key(4)] public string? ImagePath { get; set; }

    [Key(5)] public DateTime? Created { get; set; }
}

[MessagePackObject]
public class BrioProjects
{
    [Key(0)] public List<Project> Projects { get; set; } = [];
}

public class ProjectSystem : IDisposable
{
    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly IFramework _framework;
    private readonly GPoseService _gPoseService;
    private readonly SceneService _sceneService;

    public bool IsLoading => _sceneService.IsLoading;

    public bool IsEnabled = true;

    private string ProjectSaveFolder => Path.Combine(_pluginInterface.GetPluginConfigDirectory(), "Data", "Projects");
    private string BrioDataPath => Path.Combine(ProjectSaveFolder, "brio.data");

    public BrioProjects BrioProjects { get; set; } = new BrioProjects();

    public ProjectSystem(IDalamudPluginInterface pluginInterface, IFramework framework, SceneService sceneService, GPoseService gPoseService)
    {
        _pluginInterface = pluginInterface;
        _framework = framework;
        _gPoseService = gPoseService;
        _sceneService = sceneService;

        Directory.CreateDirectory(ProjectSaveFolder);

        LoadProjectData();

        gPoseService.OnGPoseStateChange += GPoseService_OnGPoseStateChange;
    }


    public void NewProject(string projectName, string? Description)
    {
        var path = Path.Combine(ProjectSaveFolder, $"{DateTime.Now:yyyy-MM-dd-hh-mm-ss}.brioproj");

        try
        {
            var scene = _sceneService.GenerateSceneFile();

            Brio.Log.Verbose($"saving new project: {path}");

            byte[] bytes = MessagePackSerializer.Serialize(scene);
            File.WriteAllBytes(path, bytes);

            BrioProjects.Projects.Add(new Project { Name = projectName, Path = path, Description = Description, Created = DateTime.UtcNow });

            SaveProjectData();
        }
        catch(Exception ex)
        {
            Brio.Log.Error(ex, $"Exception while saving new project: {projectName}");
        }
    }

    public void LoadProject(Project project, bool destroyAll)
    {
        var result = MessagePackSerializer.Deserialize<SceneFile>(File.ReadAllBytes(project.Path));
        _sceneService.LoadScene(result, destroyAll);
    }

    public void DeleteProject(Project project)
    {
        if(File.Exists(project.Path))
        {
            File.Delete(project.Path);

            BrioProjects.Projects.Remove(project);

            SaveProjectData();
        }
    }

    private void LoadProjectData()
    {
        if(File.Exists(BrioDataPath))
        {
            var bytes = File.ReadAllBytes(BrioDataPath);

            try
            {
                BrioProjects = MessagePackSerializer.Deserialize<BrioProjects>(bytes)
                    ?? throw new InvalidDataException("索引內容是空值");
                BrioProjects.Projects ??= [];
            }
            catch(Exception ex) when(ex is MessagePackSerializationException or InvalidDataException)
            {
                // 本方法在 DI 啟動時執行,往外擲＝整個插件沒有視窗也沒有指令,所以壞檔改名留底後從空清單開始。
                // 改名失敗就照樣往外擲:留著原檔繼續跑的話,下一次存檔會把它蓋掉。
                var kept = $"{BrioDataPath}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Move(BrioDataPath, kept);
                BrioProjects = new BrioProjects();
                Brio.Log.Error(ex, $"專案索引讀不出來,已改名保留為 {Path.GetFileName(kept)},這次從空清單開始。專案檔(.brioproj)本身沒有動。");
            }
        }
    }

    private void SaveProjectData()
    {
        byte[] bytes = MessagePackSerializer.Serialize(BrioProjects);

        // 專案索引只有這一份：先寫暫存檔再換名，寫到一半中斷時仍是上一份完整內容。
        FilesystemUtil.WriteAllBytesSafe(BrioDataPath, bytes);
    }

    public void DeleteAllProjects()
    {
        try
        {
            var saveFiles = Directory.EnumerateFiles(ProjectSaveFolder)
                                 .Select(f => new FileInfo(f))
                                 .ToList();

            foreach(var file in saveFiles)
            {
                file.Delete();
            }
        }
        catch(Exception ex)
        {
            Brio.Log.Error(ex, "Exception While Cleaning all AutoSaves!");
        }
    }

    private void GPoseService_OnGPoseStateChange(bool newState)
    {

    }

    public void Dispose()
    {
        _gPoseService.OnGPoseStateChange -= GPoseService_OnGPoseStateChange;
    }
}
