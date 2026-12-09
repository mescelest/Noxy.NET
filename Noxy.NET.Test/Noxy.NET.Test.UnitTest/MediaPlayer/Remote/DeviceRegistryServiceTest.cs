using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.Test.MediaPlayer.Remote;

public class DeviceRegistryServiceTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly DeviceRegistryService _service;

    public DeviceRegistryServiceTest()
    {
        _service = new(Options.Create(new ConfigRemote { MaxDeviceCount = 3 }));
    }

    private static RequestRegisterDevice Request(Guid? deviceID = null, string name = "Laptop")
    {
        return new() { DeviceID = deviceID ?? Guid.CreateVersion7(), Name = name };
    }

    [Fact]
    public async Task Register_AddsTheDevice_InNoSession()
    {
        RequestRegisterDevice request = Request();

        Guid? sessionID = await _service.Register(UserID, request, "c1");

        Assert.Null(sessionID);
        (Guid DeviceID, string Name, Guid? SessionID) device = Assert.Single(_service.GetDeviceList(UserID));
        Assert.Equal(request.DeviceID, device.DeviceID);
        Assert.Equal("Laptop", device.Name);
        Assert.Null(device.SessionID);
    }

    [Fact]
    public async Task Rename_ChangesTheNameOfARegisteredDevice()
    {
        RequestRegisterDevice request = Request();
        await _service.Register(UserID, request, "c1");

        _service.Rename(UserID, request.DeviceID, "  Kitchen  ");

        Assert.Equal("Kitchen", Assert.Single(_service.GetDeviceList(UserID)).Name);
    }

    [Fact]
    public async Task Register_StoresTheNameTrimmed()
    {
        await _service.Register(UserID, Request(name: "  Laptop  "), "c1");

        Assert.Equal("Laptop", Assert.Single(_service.GetDeviceList(UserID)).Name);
    }

    [Fact]
    public async Task Register_WithoutAName_Throws_AndAddsNoDevice()
    {
        RequestRegisterDevice request = new() { DeviceID = Guid.CreateVersion7(), Name = null };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.Register(UserID, request, "c1"));

        Assert.Empty(_service.GetDeviceList(UserID));
    }

    [Fact]
    public async Task Register_TheSameDeviceAgain_ReplacesTheConnection_AndKeepsOneEntry()
    {
        RequestRegisterDevice request = Request();
        await _service.Register(UserID, request, "c1");

        await _service.Register(UserID, request, "c2");

        Assert.Single(_service.GetDeviceList(UserID));
        Assert.Equal("c2", _service.GetConnectionID(UserID, request.DeviceID));
        Assert.Null(_service.Find("c1"));
        Assert.Equal((UserID, request.DeviceID), _service.Find("c2"));
    }

    [Fact]
    public async Task Register_AnExistingDeviceWithANewName_RenamesIt()
    {
        Guid deviceID = Guid.CreateVersion7();
        await _service.Register(UserID, Request(deviceID), "c1");

        await _service.Register(UserID, Request(deviceID, "Phone"), "c2");

        Assert.Equal("Phone", Assert.Single(_service.GetDeviceList(UserID)).Name);
    }

    [Fact]
    public async Task Register_AboveTheDeviceLimit_Throws_AndAnExistingDeviceCanStillReconnect()
    {
        RequestRegisterDevice first = Request();
        await _service.Register(UserID, first, "c1");
        await _service.Register(UserID, Request(), "c2");
        await _service.Register(UserID, Request(), "c3");

        await Assert.ThrowsAsync<TooManyDevicesException>(() => _service.Register(UserID, Request(), "c4"));
        await _service.Register(UserID, first, "c5");

        Assert.Equal(3, _service.GetDeviceList(UserID).Count);
        Assert.Null(_service.Find("c4"));
    }

    [Fact]
    public async Task Disconnect_RemovesTheDevice_AndRaisesDeviceDisconnected()
    {
        RequestRegisterDevice request = Request();
        await _service.Register(UserID, request, "c1");
        List<(Guid, Guid)> raisedList = [];
        _service.DeviceDisconnected += (user, device, _) =>
        {
            raisedList.Add((user, device));
            return Task.CompletedTask;
        };

        await _service.Disconnect("c1");

        Assert.False(_service.IsOnline(UserID, request.DeviceID));
        Assert.Empty(_service.GetDeviceList(UserID));
        Assert.Equal([(UserID, request.DeviceID)], raisedList);
    }

    [Fact]
    public async Task Disconnect_OfAReplacedOldConnection_ChangesNothing()
    {
        RequestRegisterDevice request = Request();
        await _service.Register(UserID, request, "c1");
        await _service.Register(UserID, request, "c2");
        bool raised = false;
        _service.DeviceDisconnected += (_, _, _) =>
        {
            raised = true;
            return Task.CompletedTask;
        };

        await _service.Disconnect("c1");

        Assert.True(_service.IsOnline(UserID, request.DeviceID));
        Assert.False(raised);
    }

    [Fact]
    public async Task Disconnect_OfAnUnknownConnection_ChangesNothing()
    {
        bool raised = false;
        _service.DeviceDisconnected += (_, _, _) =>
        {
            raised = true;
            return Task.CompletedTask;
        };

        await _service.Disconnect("nobody");

        Assert.False(raised);
    }

    [Fact]
    public async Task Devices_OfTwoAccounts_NeverMix()
    {
        Guid other = Guid.CreateVersion7();
        RequestRegisterDevice mine = Request();
        RequestRegisterDevice theirs = Request();
        await _service.Register(UserID, mine, "c1");
        await _service.Register(other, theirs, "c2");

        Assert.Equal(mine.DeviceID, Assert.Single(_service.GetDeviceList(UserID)).DeviceID);
        Assert.Equal(theirs.DeviceID, Assert.Single(_service.GetDeviceList(other)).DeviceID);
        Assert.False(_service.IsOnline(UserID, theirs.DeviceID));
        Assert.Null(_service.GetConnectionID(UserID, theirs.DeviceID));
    }

    [Fact]
    public async Task Find_ByConnectionID_ReturnsTheUserAndDevice_AndNullForAnUnknownOne()
    {
        RequestRegisterDevice request = Request();
        await _service.Register(UserID, request, "c1");

        Assert.Equal((UserID, request.DeviceID), _service.Find("c1"));
        Assert.Null(_service.Find("c9"));
    }

    [Fact]
    public async Task IsOnline_IsFalseAfterDisconnect()
    {
        RequestRegisterDevice request = Request();
        await _service.Register(UserID, request, "c1");
        Assert.True(_service.IsOnline(UserID, request.DeviceID));

        await _service.Disconnect("c1");

        Assert.False(_service.IsOnline(UserID, request.DeviceID));
    }

    [Fact]
    public async Task SetSession_MemberListHoldsOnlyThatSession()
    {
        RequestRegisterDevice one = Request();
        RequestRegisterDevice two = Request();
        RequestRegisterDevice three = Request();
        await _service.Register(UserID, one, "c1");
        await _service.Register(UserID, two, "c2");
        await _service.Register(UserID, three, "c3");
        Guid sessionID = Guid.CreateVersion7();
        Guid otherID = Guid.CreateVersion7();

        _service.SetSession(UserID, one.DeviceID, sessionID);
        _service.SetSession(UserID, two.DeviceID, sessionID);
        _service.SetSession(UserID, three.DeviceID, otherID);

        Assert.Equal([.. new[] { one.DeviceID, two.DeviceID }.Order()], _service.GetMemberList(UserID, sessionID).Select(x => x.DeviceID).Order());
        Assert.Equal(three.DeviceID, Assert.Single(_service.GetMemberList(UserID, otherID)).DeviceID);
        Assert.Equal(sessionID, _service.GetSessionID(UserID, one.DeviceID));
    }

    [Fact]
    public async Task GetConnectionIDList_ReturnsOnlyMembersOfTheSession()
    {
        RequestRegisterDevice one = Request();
        RequestRegisterDevice two = Request();
        await _service.Register(UserID, one, "c1");
        await _service.Register(UserID, two, "c2");
        Guid sessionID = Guid.CreateVersion7();
        _service.SetSession(UserID, one.DeviceID, sessionID);

        Assert.Equal(["c1"], _service.GetConnectionIDList(UserID, sessionID));
    }

    [Fact]
    public async Task SetSession_Null_TakesTheDeviceOutOfItsSession()
    {
        RequestRegisterDevice one = Request();
        await _service.Register(UserID, one, "c1");
        Guid sessionID = Guid.CreateVersion7();
        _service.SetSession(UserID, one.DeviceID, sessionID);

        _service.SetSession(UserID, one.DeviceID, null);

        Assert.Null(_service.GetSessionID(UserID, one.DeviceID));
        Assert.Empty(_service.GetMemberList(UserID, sessionID));
    }

    [Fact]
    public async Task Register_SameDeviceOnANewConnection_KeepsItsSession()
    {
        RequestRegisterDevice one = Request();
        await _service.Register(UserID, one, "c1");
        Guid sessionID = Guid.CreateVersion7();
        _service.SetSession(UserID, one.DeviceID, sessionID);

        Guid? after = await _service.Register(UserID, one, "c2");

        Assert.Equal(sessionID, after);
        Assert.Equal(["c2"], _service.GetConnectionIDList(UserID, sessionID));
    }

    [Fact]
    public async Task Disconnect_RemovesTheMembership()
    {
        RequestRegisterDevice one = Request();
        await _service.Register(UserID, one, "c1");
        Guid sessionID = Guid.CreateVersion7();
        _service.SetSession(UserID, one.DeviceID, sessionID);

        await _service.Disconnect("c1");

        Assert.Empty(_service.GetMemberList(UserID, sessionID));
    }

    [Fact]
    public async Task ConcurrentRegistrations_AreAllKept()
    {
        await Task.WhenAll(Enumerable.Range(0, 3).Select(index => Task.Run(() => _service.Register(UserID, Request(), $"c{index}"), TestContext.Current.CancellationToken)));

        Assert.Equal(3, _service.GetDeviceList(UserID).Count);
    }

    [Fact]
    public async Task Register_ASecondDeviceOnTheSameConnection_ReplacesTheFirst_AndRaisesItsDisconnect()
    {
        RequestRegisterDevice first = Request();
        RequestRegisterDevice second = Request();
        await _service.Register(UserID, first, "c1");
        List<Guid> raisedList = [];
        _service.DeviceDisconnected += (_, device, _) =>
        {
            raisedList.Add(device);
            return Task.CompletedTask;
        };

        await _service.Register(UserID, second, "c1");

        Assert.Equal(second.DeviceID, Assert.Single(_service.GetDeviceList(UserID)).DeviceID);
        Assert.False(_service.IsOnline(UserID, first.DeviceID));
        Assert.Equal([first.DeviceID], raisedList);
        await _service.Disconnect("c1");
        Assert.Empty(_service.GetDeviceList(UserID));
    }
}
