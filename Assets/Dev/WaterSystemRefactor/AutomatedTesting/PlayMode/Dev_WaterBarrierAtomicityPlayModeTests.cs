using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

[Category("WaterLifecycle")]
public sealed class Dev_WaterBarrierAtomicityPlayModeTests : WaterPlayModeFixture
{
    [UnityTest]
    public IEnumerator BarrierBatch_RejectionPreservesOverwrittenEdges_AndResetReplaysBeforeObservers()
    {
        WaterControllerFixture fixture = CreateControllerFixture();
        Vector2Int edgeCell = Vector2Int.right;
        Vector2Int invalidCell = new Vector2Int(99, 99);

        Assert.That(fixture.Controller.TryCommitBarrierBatch(new[]
        {
            new WaterBarrierEdge(true, edgeCell, 8f, 0.25f)
        }), Is.True);

        bool rejected = fixture.Controller.TryCommitBarrierBatch(new[]
        {
            new WaterBarrierEdge(true, edgeCell, 12f, 0.75f),
            new WaterBarrierEdge(false, invalidCell, 3f, 0.5f)
        });
        WaterAssert.Multiple(() =>
        {
            Assert.That(rejected, Is.False);
            Assert.That(fixture.Controller.TryGetBarrierX(edgeCell, out float height, out float seepage), Is.True);
            Assert.That(height, Is.EqualTo(8f).Within(Tolerance));
            Assert.That(seepage, Is.EqualTo(0.25f).Within(Tolerance));
        });

        int resetCount = 0;
        bool observerSawBarrier = false;
        System.Action<WaterController> observer = controller =>
        {
            resetCount++;
            observerSawBarrier = controller.TryGetBarrierX(edgeCell, out float height, out float seepage) &&
                                 Mathf.Abs(height - 8f) < Tolerance && Mathf.Abs(seepage - 0.25f) < Tolerance;
        };
        fixture.Controller.OnWaterSimulationReset += observer;
        Assert.That(fixture.Controller.ResetSimulation(), Is.True);
        fixture.Controller.OnWaterSimulationReset -= observer;

        WaterAssert.Multiple(() =>
        {
            Assert.That(resetCount, Is.EqualTo(1));
            Assert.That(observerSawBarrier, Is.True);
            Assert.That(fixture.Controller.TryGetBarrierX(edgeCell, out float height, out float seepage), Is.True);
            Assert.That(height, Is.EqualTo(8f).Within(Tolerance));
            Assert.That(seepage, Is.EqualTo(0.25f).Within(Tolerance));
        });
        yield return null;
    }
}
