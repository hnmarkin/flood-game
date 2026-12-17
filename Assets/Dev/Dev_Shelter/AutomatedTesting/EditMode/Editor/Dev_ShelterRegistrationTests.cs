using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class Dev_ShelterRegistrationTests
{
    private GameObject _host;
    private ShelterController _controller;

    [SetUp]
    public void SetUp()
    {
        _host = new GameObject("Shelter registration test");
        _host.SetActive(false);
        _controller = _host.AddComponent<ShelterController>();
    }

    [TearDown]
    public void TearDown()
    {
        if (_host != null)
            Object.DestroyImmediate(_host);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TryRegisterShelter_RejectsMissingOrInvalidCandidateWithoutMutationOrEvents(bool seedInvalidRecord)
    {
        SeedCandidates(Vector3Int.zero, seedInvalidRecord);
        int placedEvents = 0;
        int changedEvents = 0;
        _controller.OnShelterPlaced += _ => placedEvents++;
        _controller.OnSheltersChanged += () => changedEvents++;

        bool registered = _controller.TryRegisterShelter(
            new ShelterTypeDefinition(), Vector3Int.zero, Vector3.one,
            new List<string> { "caller-zone" }, new Dictionary<string, int> { ["caller-zone"] = 40 },
            0.8f, out PlacedShelterData shelter);

        Assert.That(registered, Is.False);
        Assert.That(shelter, Is.Null);
        Assert.That(_controller.GetAllPlacedShelters(), Is.Empty);
        Assert.That(placedEvents, Is.Zero);
        Assert.That(changedEvents, Is.Zero);
    }

    [Test]
    public void TryRegisterShelter_UsesSharedEligibilityAndPreservesCallerInputsAndEventOrder()
    {
        Vector3Int requestedCell = new(4, -2, 0);
        SeedCandidates(requestedCell, false, true);
        List<string> callerZones = new() { "caller-zone" };
        Dictionary<string, int> callerPopulations = new() { ["caller-zone"] = 40 };
        Vector3 requestedPosition = new(12f, -3f, 0f);
        ShelterTypeDefinition requestedType = new() { shelterTypeName = "Requested type", capacity = 75 };
        List<string> events = new();
        _controller.OnShelterPlaced += placed =>
        {
            events.Add("placed");
            Assert.That(_controller.GetAllPlacedShelters(), Does.Contain(placed));
            Assert.That(placed.estimatedPeopleProtected, Is.EqualTo(32));
            Assert.That(_controller.GetProtectedPopulationForZone("caller-zone"), Is.EqualTo(32));
        };
        _controller.OnSheltersChanged += () => events.Add("changed");

        bool registered = _controller.TryRegisterShelter(
            requestedType, requestedCell, requestedPosition, callerZones, callerPopulations,
            0.8f, out PlacedShelterData shelter);

        Assert.That(registered, Is.True);
        Assert.That(shelter, Is.Not.Null);
        Assert.That(shelter.tileCell, Is.EqualTo(requestedCell));
        Assert.That(shelter.worldPosition, Is.EqualTo(requestedPosition));
        Assert.That(shelter.shelterTypeName, Is.EqualTo("Requested type"));
        Assert.That(shelter.associatedZoneGeoids, Is.EqualTo(callerZones));
        Assert.That(shelter.estimatedPeopleProtected, Is.EqualTo(32));
        Assert.That(events, Is.EqualTo(new[] { "placed", "changed" }));
    }

    private void SeedCandidates(Vector3Int tileCell, bool seedInvalidRecord, bool valid = false)
    {
        List<ShelterCandidateResult> candidates =
            (List<ShelterCandidateResult>)typeof(ShelterController)
                .GetField("_candidateResults", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(_controller);
        candidates.Clear();
        if (seedInvalidRecord || valid)
        {
            candidates.Add(new ShelterCandidateResult
            {
                tileCell = tileCell,
                isValid = valid,
                associatedZoneGeoids = new List<string> { "candidate-zone" }
            });
        }

        typeof(ShelterController).GetField("_hasCachedCandidates", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(_controller, true);
    }
}
