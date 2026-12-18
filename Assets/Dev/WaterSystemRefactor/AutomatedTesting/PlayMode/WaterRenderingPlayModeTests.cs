using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

[Category("WaterRendering")]
public sealed class WaterRenderingPlayModeTests : WaterPlayModeFixture
{
    // Tests: initial and dirty-cell rendering

    [UnityTest]
    public IEnumerator Teardown_DetachesRendererAndInitializationRebindsIt()
    {
        WaterRenderingFixture rendering = CreateRenderingFixture(0.5f);
        WaterControllerFixture water = CreateControllerFixture(initialize: false);
        SetSerializedField(water.Controller, "waterRenderer", rendering.Renderer);
        SetSerializedField(water.Controller, "mapDef", rendering.Map);
        Assert.That(water.Controller.InitializeRuntimeState(), Is.True);
        rendering.Renderer.Initialize(rendering.State, rendering.Accessor);
        Vector3Int cell = Vector3Int.zero;

        Assert.That(water.Coordinator.Teardown().Succeeded, Is.True);
        Assert.That(rendering.State.TrySetWaterDepth(Vector2Int.zero, 2f), Is.True);
        rendering.Renderer.ApplyDirty();
        Assert.That(rendering.Tilemap.GetTile(cell), Is.SameAs(rendering.ShallowTile));

        Assert.That(water.Coordinator.NotifyLoadingCompleted().Succeeded, Is.True);
        Assert.That(water.Controller.TrySetWaterDepth(Vector2Int.zero, 2f), Is.True);
        Assert.That(rendering.Tilemap.GetTile(cell), Is.SameAs(rendering.DeepTile));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Renderer_Initialize_RendersEveryExistingCellWithResolvedTileAndTint()
    {
        // Arrange
        WaterRenderingFixture fixture = CreateRenderingFixture(0.5f);

        // Act
        fixture.Renderer.Initialize(fixture.State, fixture.Accessor);
        yield return null;

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(0, 0, 0)), Is.SameAs(fixture.ShallowTile));
            Assert.That(fixture.Tilemap.GetColor(new Vector3Int(0, 0, 0)), Is.EqualTo(fixture.ShallowTint));
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(1, 0, 0)), Is.SameAs(fixture.DryTile));
            Assert.That(fixture.Tilemap.GetColor(new Vector3Int(1, 0, 0)), Is.EqualTo(fixture.DryTint));
            Assert.That(fixture.State.GetWaterDepth(Vector2Int.zero), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(fixture.State.DirtyCells, Is.Empty);
        });
    }

    [UnityTest]
    public IEnumerator Renderer_DirtyCellUpdate_ChangesOnlyRequestedProjectionWithoutWritingSimulation()
    {
        // Arrange
        WaterRenderingFixture fixture = CreateRenderingFixture(0f);
        fixture.Renderer.Initialize(fixture.State, fixture.Accessor);
        Assert.That(fixture.State.TrySetWaterDepth(Vector2Int.zero, 2f), Is.True);

        // Act
        fixture.Renderer.ApplyDirty();
        yield return null;

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(0, 0, 0)), Is.SameAs(fixture.DeepTile));
            Assert.That(fixture.Tilemap.GetColor(new Vector3Int(0, 0, 0)), Is.EqualTo(fixture.DeepTint));
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(1, 0, 0)), Is.SameAs(fixture.DryTile));
            Assert.That(fixture.State.GetWaterDepth(Vector2Int.zero), Is.EqualTo(2f).Within(Tolerance));
            Assert.That(fixture.State.DirtyCells, Is.Empty);
        });
    }

    [UnityTest]
    public IEnumerator Renderer_NullTilemapEntry_SkipsEntryAndRendersRemainingTilemap()
    {
        // Arrange
        WaterRenderingFixture fixture = CreateRenderingFixture(0.5f, includeNullTilemap: true);

        // Act
        fixture.Renderer.Initialize(fixture.State, fixture.Accessor);
        yield return null;

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(0, 0, 0)), Is.SameAs(fixture.ShallowTile));
            Assert.That(fixture.State.GetWaterDepth(Vector2Int.zero), Is.EqualTo(0.5f).Within(Tolerance));
        });
    }

    [UnityTest]
    public IEnumerator Renderer_MissingDefinition_UsesFallbackTintWithoutMutatingWater()
    {
        // Arrange
        WaterRenderingFixture fixture = CreateRenderingFixture(0.5f, rendererDefinitionAssigned: false);
        float before = fixture.State.GetWaterDepth(Vector2Int.zero);

        // Act
        fixture.Renderer.Initialize(fixture.State, fixture.Accessor);
        yield return null;

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(0, 0, 0)), Is.Null);
            Assert.That(fixture.State.GetWaterDepth(Vector2Int.zero), Is.EqualTo(before).Within(Tolerance));
            Assert.That(fixture.State.DirtyCells, Is.Empty);
        });
    }

    [UnityTest]
    public IEnumerator Renderer_NullStateOrMap_ReturnsWithoutTilemapOrStateChanges()
    {
        // Arrange
        WaterRenderingFixture fixture = CreateRenderingFixture(0.5f);

        // Act
        fixture.Renderer.Initialize(null, fixture.Accessor);
        fixture.Renderer.Initialize(fixture.State, null);
        fixture.Renderer.ApplyDirty();
        yield return null;

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Tilemap.GetTile(new Vector3Int(0, 0, 0)), Is.Null);
            Assert.That(fixture.State.GetWaterDepth(Vector2Int.zero), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(fixture.State.DirtyCells, Is.Empty);
        });
    }
}
