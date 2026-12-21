using TallTales.Core.Dialogue;

namespace TallTales.Core.Tests;

public class VoiceTests
{
    static VoiceCast Cast()
    {
        var cast = new VoiceCast();
        cast.Load("""
            {
              // comments and trailing commas, like the rest of the data
              "narrator": "Old Tess",
              "silent": ["{lead}"],
              "voices": {
                "Old Tess": { "voice": "af_heart", "speed": 0.9 },
                "Tess": "af_sky",
                "Johnny Appleseed": { "voice": "am_echo" },
                "Gran": { "voice": "af_kore", "speed": 0.9, "pitch": 0.94, "waver": 0.6 },
              },
              "speakers": { "Barefoot Stranger": "Johnny Appleseed" },
              "conversations": { "act*_card": { "Tess": "Old Tess" } },
              "say": { "hodag": "hoe-dag" },
            }
            """, "voices.json");
        return cast;
    }

    [Fact]
    public void Each_line_is_spoken_by_its_cast_member()
    {
        var cast = Cast();
        Assert.Equal("Old Tess", cast.CastOf("hollis_intro", null));                   // narration
        Assert.Equal("Tess", cast.CastOf("fire_tess", "Tess"));
        Assert.Equal("Old Tess", cast.CastOf("act3_card", "Tess"));                    // recast in the act cards
        Assert.Equal("Johnny Appleseed", cast.CastOf("stranger_seeds", "Barefoot Stranger"));
        Assert.Null(cast.CastOf("amos_intro", "{lead}"));                              // the player's own lines
        Assert.Equal(new VoiceDef("af_heart", 0.9), cast.VoiceOf("act1_card", "Tess"));
        Assert.Equal(new VoiceDef("af_sky"), cast.VoiceOf("fire_tess", "Tess"));
        Assert.Null(cast.VoiceOf("x", "Somebody New"));                                // cast, but no voice yet
        Assert.Equal(new VoiceDef("af_kore", 0.9, 0.94, 0.6), cast.VoiceOf("x", "Gran"));
    }

    [Fact]
    public void Words_are_respelled_and_the_lead_named_for_the_voice()
    {
        Assert.Equal("Wren saw the hoe-dag. hoe-dag!", Cast().Spoken("{lead} saw the hodag. Hodag!", "Wren"));
        Assert.Equal("The hodags", Cast().Spoken("The hodags", "Wren"));               // whole words only
        Assert.Equal("It was... yes.", Cast().Spoken("...It was... yes.", "Wren"));   // a leading "..." is read out
    }

    [Fact]
    public void A_clip_is_named_by_its_speaker_and_words()
    {
        // Pinned: every recording is found by this name, so changing how it's made orphans them all.
        Assert.Equal(VoiceCast.ClipId("Tess", "Hello."), VoiceCast.ClipId("Tess", "Hello."));
        Assert.NotEqual(VoiceCast.ClipId("Tess", "Hello."), VoiceCast.ClipId("Tess", "Hello!"));
        Assert.NotEqual(VoiceCast.ClipId("Tess", "Hello."), VoiceCast.ClipId("Gran", "Hello."));
        Assert.NotEqual(VoiceCast.ClipId(null, "Hello."), VoiceCast.ClipId("Tess", "Hello."));
        Assert.Equal(PinnedHelloFromTess, VoiceCast.ClipId("Tess", "Hello."));
    }

    const string PinnedHelloFromTess = "902840c9635b2b5e";   // sha1("Tess\nHello.")[..16]

    [Fact]
    public void Only_lines_with_words_and_a_speaker_to_voice_them_are_listed()
    {
        var dialogue = new DialogueBook();
        dialogue.Load("""
            { "talk": [
                "The fire crackles.",
                { "speaker": "{lead}", "text": "Hello?" },
                { "speaker": "Tess", "text": "..." },
                { "speaker": "Tess", "text": "Hi!", "choices": [{ "text": "Hi." }, { "text": "Bye." }] },
                { "speaker": "Gran", "text": "Over my dead body." }
            ] }
            """, "talk.json");
        var lines = Cast().Lines(dialogue).ToList();
        Assert.Equal(["Old Tess", "Tess", "Gran"], lines.Select(l => l.Cast));
        Assert.Equal([0, 3, 4], lines.Select(l => l.Index));
    }

    [Fact]
    public void Someone_who_speaks_without_a_voice_is_a_problem()
    {
        var dialogue = new DialogueBook();
        dialogue.Load("""{ "talk": [{ "speaker": "Ada", "text": "Over my dead body." }] }""", "talk.json");
        var problems = Maps.WorldCheck.Problems(new GameContent { Dialogue = dialogue, Voices = Cast() });
        Assert.Contains(problems, p => p.Contains("'Ada' speaks") && p.Contains("no voice"));
    }
}
