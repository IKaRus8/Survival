using System;
using System.Collections.Generic;
using System.Linq;
using Data.Interfaces.Constants;
using Logic.Installers;
using Logic.Interfaces.Unity;
using Logic.Services;
using Logic.Services.Input;
using NUnit.Framework;
using UI.Buttons;
using UI.Input;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using Utilities;

public sealed class AssemblyBoundaryTests
{
    private const string RuntimeAssemblyName = "Survival";
    private const string EditorAssemblyName = "Survival.Editor";
    private const string MenuScenePath = "Assets/Scenes/MenuScene.unity";
    private const string SurvivalScenePath = "Assets/Scenes/SurvivalLevelScene.unity";
    private const string DefendScenePath = "Assets/Scenes/DefendLevelScene.unity";
    private const string ProjectContextPath = "Assets/Resources/ProjectContext.prefab";

    [Test]
    public void CompositionAndInputCompileInSurvivalAndDrawerInEditor()
    {
        var runtimeTypes = new[]
        {
            typeof(ProjectContextInstaller), typeof(CommonLevelInstaller), typeof(LevelSceneInstaller),
            typeof(DefendLevelInstaller), typeof(SceneLoader), typeof(FloatingJoystick), typeof(MobileInput),
            typeof(IInput), typeof(RequiredReferenceAttribute)
        };
        foreach (var type in runtimeTypes)
        {
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo(RuntimeAssemblyName), type.FullName);
        }

        Assert.That(typeof(RequiredReferenceDrawer).Assembly.GetName().Name, Is.EqualTo(EditorAssemblyName));
        Assert.That(typeof(AssemblyBoundaryTests).Assembly.GetName().Name, Is.EqualTo(EditorAssemblyName));

        var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.Editor).ToDictionary(assembly => assembly.name);
        var runtimeReferences = assemblies[RuntimeAssemblyName].assemblyReferences.Select(reference => reference.name);
        Assert.That(runtimeReferences, Is.SupersetOf(new[] { "Core", "Core.Domain", "Unity.InputSystem", "Unity.Addressables", "Zenject" }));
        Assert.That(runtimeReferences, Does.Not.Contain(EditorAssemblyName));

        var editorAssembly = assemblies[EditorAssemblyName];
        Assert.That(editorAssembly.flags.HasFlag(AssemblyFlags.EditorAssembly), Is.True);
        Assert.That(editorAssembly.assemblyReferences.Select(reference => reference.name), Does.Contain(RuntimeAssemblyName));

        var coreReferences = assemblies["Core"].assemblyReferences.Select(reference => reference.name);
        Assert.That(coreReferences, Does.Contain("Core.Domain"));
        Assert.That(coreReferences.Concat(assemblies["Core.Domain"].assemblyReferences.Select(reference => reference.name)),
            Has.None.EqualTo(RuntimeAssemblyName).And.None.EqualTo(EditorAssemblyName));
    }

    [Test]
    public void ImportedScenesAndPrefabsHaveNoMissingScripts()
    {
        var assetPaths = AssetDatabase.GetAllAssetPaths();
        var scenePaths = assetPaths.Where(path => path.StartsWith("Assets/Scenes/", StringComparison.Ordinal)
            && path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase));
        var prefabPaths = assetPaths.Where(path => path.StartsWith("Assets/Prefabs/", StringComparison.Ordinal)
            && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)).Append(ProjectContextPath);
        var missingScripts = new List<string>();

        foreach (string scenePath in scenePaths)
        {
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                Assert.That(scene.IsValid() && scene.isLoaded, Is.True, scenePath);
                foreach (var root in scene.GetRootGameObjects())
                {
                    CollectMissingScripts(root, scenePath, missingScripts);
                }
            }
            finally
            {
                if (scene.IsValid())
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }

        foreach (string prefabPath in prefabPaths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, prefabPath);
            CollectMissingScripts(prefab, prefabPath, missingScripts);
        }

        Assert.That(missingScripts, Is.Empty, string.Join(Environment.NewLine, missingScripts));
    }

    [Test]
    public void GameplayAddressablesResolveByGuidAndKey()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert.That(settings, Is.Not.Null);
        var entries = settings.groups.Where(group => group != null).SelectMany(group => group.entries).ToArray();
        foreach (var entry in entries)
        {
            Assert.That(entry.MainAsset, Is.Not.Null, $"{entry.parentGroup.Name}/{entry.address} ({entry.guid})");
        }

        var requiredKeys = new[]
        {
            Constants.Scenes.MenuScene, Constants.Scenes.SurvivalLevelScene,
            Constants.Hero.Id.SimpleHero, Constants.Hero.Id.DefendHero,
            Constants.Enemy.Id.SimpleEnemy, Constants.Enemy.Id.NavEnemy,
            Constants.Orbs.HealOrb, Constants.Vfx.ElectroHit,
            "grid_plane", "bullet", "SettingsPopup", "GameEndedPopup"
        };
        foreach (string key in requiredKeys)
        {
            var matches = entries.Where(entry => entry.address == key).ToArray();
            Assert.That(matches, Has.Length.EqualTo(1), key);
            var entry = matches[0];
            var schema = entry.parentGroup.GetSchema<BundledAssetGroupSchema>();
            Assert.That(schema, Is.Not.Null, key);
            Assert.That(entry.parentGroup.IncludeInBuild && schema.IncludeAddressInCatalog, Is.True, key);

            switch (key)
            {
                case Constants.Scenes.MenuScene:
                    Assert.That(entry.AssetPath, Is.EqualTo(MenuScenePath), key);
                    break;
                case Constants.Scenes.SurvivalLevelScene:
                    Assert.That(entry.AssetPath, Is.EqualTo(SurvivalScenePath), key);
                    break;
                default:
                    Assert.That(entry.MainAsset, Is.InstanceOf<GameObject>(), key);
                    break;
            }

            if (key == "bullet")
            {
                Assert.That(schema.IncludeGUIDInCatalog, Is.True, key);
            }
        }
    }

    [Test]
    public void DefendIsExcludedFromTheNormalEntryPath()
    {
        var enabledScenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path);
        Assert.That(enabledScenes, Does.Not.Contain(DefendScenePath));

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert.That(settings, Is.Not.Null);
        string defendGuid = AssetDatabase.AssetPathToGUID(DefendScenePath);
        Assert.That(defendGuid, Is.Not.Empty, DefendScenePath);
        Assert.That(settings.FindAssetEntry(defendGuid, includeImplicit: true), Is.Null, DefendScenePath);
        var addresses = settings.groups.Where(group => group != null)
            .SelectMany(group => group.entries).Select(entry => entry.address);
        Assert.That(addresses, Does.Not.Contain(Constants.Scenes.DefendLevelScene));

        var menu = EditorSceneManager.OpenPreviewScene(MenuScenePath);
        try
        {
            Assert.That(menu.IsValid() && menu.isLoaded, Is.True, MenuScenePath);
            var buttons = menu.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DefendPlayButton>(true));
            Assert.That(buttons.Any(button => button.isActiveAndEnabled), Is.False, MenuScenePath);
        }
        finally
        {
            if (menu.IsValid())
            {
                EditorSceneManager.ClosePreviewScene(menu);
            }
        }
    }

    private static void CollectMissingScripts(GameObject root, string assetPath, List<string> missingScripts)
    {
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
            if (count > 0)
            {
                string objectPath = AnimationUtility.CalculateTransformPath(transform, root.transform);
                missingScripts.Add($"{assetPath}: {root.name}/{objectPath} ({count})");
            }
        }
    }
}
