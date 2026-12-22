using Albion.Network;
using Serilog;
using System;
using System.Collections.Generic;

namespace AlbionDataAvalonia.Network.Events;

/// <summary>A character nearby, or the player, put on or took off gear.</summary>
public class CharacterEquipmentChangedEvent : BaseEvent
{
    public long? ObjectId { get; }
    public int[] Equipment { get; } = [];
    public int? MainHandItemIndex => CharacterEquipment.MainHand(Equipment);

    public CharacterEquipmentChangedEvent(Dictionary<byte, object> parameters) : base(parameters)
    {
        Log.Verbose("Got {PacketType} packet.", GetType());
        try
        {
            if (parameters.TryGetValue(0, out object? objectId))
            {
                ObjectId = objectId.ToLong();
            }

            if (parameters.TryGetValue(2, out object? equipment))
            {
                Equipment = CharacterEquipment.Read(equipment);
            }
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
        }
    }
}
