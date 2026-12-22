using System;

namespace AlbionDataAvalonia.Network.Events;

/// <summary>
/// A character's worn gear as the game sends it: one item index per slot, 0 for an empty slot.
/// Slot 0 is the main hand, so it names the weapon.
/// </summary>
public static class CharacterEquipment
{
    public const int MainHandSlot = 0;

    public static int[] Read(object? value) => value switch
    {
        int[] ints => ints,
        short[] shorts => Array.ConvertAll(shorts, x => (int)x),
        byte[] bytes => Array.ConvertAll(bytes, x => (int)x),
        long[] longs => Array.ConvertAll(longs, x => (int)x),
        object[] objects => Array.ConvertAll(objects, x => x is byte or short or int or long ? (int)x.ToLong() : 0),
        _ => []
    };

    public static int? MainHand(int[] equipment) =>
        equipment.Length > MainHandSlot && equipment[MainHandSlot] > 0 ? equipment[MainHandSlot] : null;
}
