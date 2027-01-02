#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using Data;
using Data.Interfaces;
using Data.Interfaces.Constants;
using Data.Models;
using Data.Models.Enemy;
using Logic.Providers.Level;
using Logic.Unity.Orbs;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class OrbConfigurationTests
{
    [Test]
    public void DefaultDropKeepsChanceAndResolvesHealPrefab()
    {
        const string prefabPath = "Assets/Prefabs/Level/Orbs/HealOrb.prefab";
        var drop = new OrbSpawnConfigProvider(new GameSettings()).Config.OrbSpawnParameters.Single();

        Assert.That(drop.Id, Is.EqualTo("orb.heal"));
        Assert.That(drop.Chance, Is.EqualTo(0.1f));

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert.That(settings, Is.Not.Null);
        var paths = settings.groups
            .Where(group => group != null)
            .SelectMany(group => group.entries)
            .Where(entry => entry.address == drop.Id)
            .Select(entry => entry.AssetPath)
            .ToArray();
        Assert.That(paths, Is.EqualTo(new[] { prefabPath }));

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[0]);
        Assert.That(prefab, Is.Not.Null);
        Assert.That(prefab.GetComponent<HealOrb>(), Is.Not.Null);
    }

    [TestCase(null, "[Orbs] Пустой ID сферы в настройках выпадения.")]
    [TestCase(" ", "[Orbs] Пустой ID сферы в настройках выпадения.")]
    [TestCase("orb.exp", "[Orbs] Неизвестный ID сферы 'orb.exp' в настройках выпадения.")]
    public void InvalidIdIsReportedAndExcluded(string id, string warning)
    {
        LogAssert.Expect(LogType.Warning, warning);

        var provider = new OrbSpawnConfigProvider(new Settings(new OrbSpawnParameters(id, 1f)));

        Assert.That(provider.Config.OrbSpawnParameters, Is.Empty);
    }

    [Test]
    public void EmptySettingsHaveNoDrops()
    {
        var provider = new OrbSpawnConfigProvider(new Settings());

        Assert.That(provider.Config.OrbSpawnParameters, Is.Empty);
    }

    [Test]
    public void RepeatedIdIsReportedAndAllOccurrencesAreExcluded()
    {
        LogAssert.Expect(LogType.Warning, "[Orbs] Повторный ID сферы 'orb.heal' в настройках выпадения.");

        var provider = new OrbSpawnConfigProvider(new Settings(
            new OrbSpawnParameters(Constants.Orbs.HealOrb, 0.1f),
            new OrbSpawnParameters(Constants.Orbs.HealOrb, 0.2f),
            new OrbSpawnParameters(Constants.Orbs.HealOrb, 0.3f)));

        Assert.That(provider.Config.OrbSpawnParameters, Is.Empty);
    }

    [TestCase(-0.1f)]
    [TestCase(1.1f)]
    [TestCase(float.NaN)]
    public void InvalidChanceIsReportedAndExcluded(float chance)
    {
        LogAssert.Expect(LogType.Warning, "[Orbs] Шанс выпадения сферы 'orb.heal' должен быть от 0 до 1.");

        var provider = new OrbSpawnConfigProvider(new Settings(new OrbSpawnParameters(Constants.Orbs.HealOrb, chance)));

        Assert.That(provider.Config.OrbSpawnParameters, Is.Empty);
    }

    private sealed class Settings : IGameSettings
    {
        public IReadOnlyCollection<EnemySpawnSettings> SpawnSettings => Array.Empty<EnemySpawnSettings>();
        public OrbSpawnConfig OrbSpawnConfig { get; }

        public Settings(params OrbSpawnParameters[] parameters)
        {
            OrbSpawnConfig = new OrbSpawnConfig(parameters);
        }
    }
}
#endif
