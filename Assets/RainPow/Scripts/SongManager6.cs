using System.Collections.Generic;
using UnityEngine;
public class SongManager6 : SongManager
{  
   protected override void AssignLanes(ICollection<Melanchall.DryWetMidi.Interaction.Note> notes)
   {
        foreach (var lane in lanes)
        {
            lane.useMidiNumber = false; // The note restriction
        }
   }
}