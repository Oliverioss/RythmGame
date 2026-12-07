using System.Collections.Generic;
using UnityEngine;
public class SongManager4 : SongManager
{
    protected override void AssignLanes(ICollection<Melanchall.DryWetMidi.Interaction.Note> notes)
    {
        foreach (var lane in lanes)
        {
            lane.useMidiNumber = false; // La note restriction
        }
    }
}