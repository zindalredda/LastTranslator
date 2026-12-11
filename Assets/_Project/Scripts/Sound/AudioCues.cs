using System.Collections.Generic;

namespace LastTranslator.Sound
{
    /// <summary>
    /// 장면과 연출에 어떤 소리를 붙일지 정하는 표.
    /// 장면(# scene:)마다 환경음과 음악을 정한다. null = 지금 것을 그대로, "" = 끈다.
    /// 연출(# fx:) 중 소리가 있는 것은 효과음 이름으로 바꾼다. Ink의 # sfx: 는 이름 그대로 재생한다.
    /// </summary>
    public static class AudioCues
    {
        public const string TitleMusic = "bgm_title";
        public const string EgoDrone = "ego_drone";

        static readonly Dictionary<string, (string amb, string music)> Scenes = new Dictionary<string, (string, string)>
        {
            // 바다와 바깥
            { "deck", ("amb_sea", "bgm_daily") },
            { "helipad", ("amb_sea", "bgm_daily") },
            { "sea_hanla", ("amb_sea", "bgm_daily") },
            { "sea_dusk", ("amb_sea", "bgm_ending") },
            { "helicopter", ("amb_helicopter", "bgm_tension") },
            // 기지 안
            { "lab", ("amb_station", "bgm_daily") },
            { "control_room", ("amb_station", "bgm_daily") },
            { "corridor", ("amb_station", "bgm_daily") },
            { "cafeteria", ("amb_station", "bgm_daily") },
            { "quarters", ("amb_station", "bgm_daily") },
            { "quarters_night", ("amb_station", "bgm_daily") },
            { "quarters_bath", ("amb_station", "") },
            { "ward_7", ("amb_station", "bgm_memory") },
            { "briefing_room", ("amb_station", "bgm_tension") },
            { "briefing_room_3", ("amb_station", "bgm_tension") },
            { "briefing_room_4", ("amb_station", "bgm_tension") },
            { "dohyun_office", ("amb_station", "bgm_tension") },
            // 공명
            { "resonance_room", ("amb_resonance", "bgm_resonance") },
            { "resonance_room_live", ("amb_resonance", "bgm_tension") },
            { "chorus_memory", ("amb_chorus", "bgm_memory") },
            { "memory_edge", ("amb_chorus", "bgm_memory") },
            { "dream", ("amb_chorus", "bgm_memory") },
            { "chorus_harmony", ("amb_chorus", "bgm_harmony") },
            // 엔딩
            { "nursing_home", ("amb_room", "bgm_ending") },
            // 빈 화면: 환경음만 끄고 음악은 이어 간다
            { "black", ("", null) },
            { "white", ("", "") },
        };

        static readonly Dictionary<string, string> Fx = new Dictionary<string, string>
        {
            { "connect_start", "connect" },
            { "disconnect_white", "disconnect" },
            { "intensity4_shake", "rumble" },
            { "intensity4_shake_private", "rumble" },
            { "countdown_10", "countdown" },
            { "countdown_15", "countdown" },
            { "strike_clock", "clock_strike" },
            { "flashlight_3", "flashlight_click" },
            { "chorus_flash_2long", "tone_two_long" },
            { "chorus_two_long", "tone_two_long" },
            { "chorus_flash_3", "tone_three_short" },
            { "chorus_three_flashes", "tone_three_short" },
            { "screen_blink_3", "tone_three_short" },
            { "harmony_sent", "harmony_sent" },
            { "rim_bounce", "rim_bounce" },
            { "name_dissonance", "dissonance" },
            { "glyph_log_add_001", "glyph_log" },
            { "glyph_log_add_002", "glyph_log" },
            { "glyph_log_decode", "glyph_log" },
            { "glyph_unreadable_001", "glyph_shimmer" },
            { "text_to_glyphs", "glyph_shimmer" },
            { "choices_as_glyphs", "glyph_shimmer" },
            { "edge_lights_flicker", "shimmer" },
            { "tone_turns_cloudy", "tone_cloudy" },
            { "memory_fade", "fade_down" },
            { "vision_fading_lights", "fade_down" },
            { "vision_edge_lights_out", "fade_down" },
            { "chorus_fade_fast", "fade_down" },
            { "diary_open", "page" },
            { "diary_rewrite", "pen" },
            { "note_erased_i", "pen" },
            { "recorder_counter_213", "recorder_click" },
            { "cup_ripple", "drip" },
            { "flashback_glass_tap", "glass_tap_3" },
            { "hidden_wish_tone", "echo_soft" },
        };

        /// <summary>장면의 (환경음, 음악). 표에 없으면 둘 다 null (그대로).</summary>
        public static (string amb, string music) ForScene(string scene) =>
            scene != null && Scenes.TryGetValue(scene, out var v) ? v : (null, null);

        public static string ForFx(string fx) => fx != null && Fx.TryGetValue(fx, out var v) ? v : null;
    }
}
