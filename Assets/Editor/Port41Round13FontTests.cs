using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

public static class Port41Round13FontTests
{
    private const string UiRoot = "Assets/Resources/ui";
    private const int MaxAtlas = 1024;
    private const string DynamicFont = "Assets/Resources/fonts/Dynamic.asset";
    private const string JapaneseFont = "Assets/Resources/fonts/黑体.asset";
    private const string LatinFallback = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";

    public static void Run()
    {
        var fonts = new HashSet<TMP_FontAsset>();
        var pending = new Queue<TMP_FontAsset>();
        var bindings = new HashSet<(TMP_FontAsset, Material)>();
        int labels = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { UiRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(prefab != null, path + " must load as a real prefab");
            foreach (TMP_Text label in prefab.GetComponentsInChildren<TMP_Text>(true))
            {
                labels++;
                Require(label.font != null && label.fontSharedMaterial != null,
                    path + "/" + label.name + " must have a font and material");
                if (bindings.Add((label.font, label.fontSharedMaterial)))
                    Require(label.fontSharedMaterial.GetTexture("_MainTex") == label.font.atlasTexture,
                        path + "/" + label.name + " material must sample the assigned font atlas");
                pending.Enqueue(label.font);
            }
        }
        Require(labels > 3000, "Expected the staged UI label inventory.");
        pending.Enqueue(TMP_Settings.defaultFontAsset);
        foreach (TMP_FontAsset font in TMP_Settings.fallbackFontAssets) pending.Enqueue(font);
        while (pending.Count != 0)
        {
            var font = pending.Dequeue();
            if (font == null || !fonts.Add(font)) continue;
            VerifyAtlasBudget(font);
            if (font.fallbackFontAssetTable == null) continue;
            foreach (TMP_FontAsset fallback in font.fallbackFontAssetTable) pending.Enqueue(fallback);
        }

        var primary = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DynamicFont);
        var japanese = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JapaneseFont);
        var latin = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LatinFallback);
        Require(TMP_Settings.fallbackFontAssets.Contains(japanese) && TMP_Settings.fallbackFontAssets.Contains(latin),
            "The configured global chain must expose the Japanese and Latin/symbol faces.");
        VerifyRenderedGlyph(primary, '植');
        VerifyRenderedGlyph(primary, '★');
        VerifyRenderedGlyph(japanese, '仮');
        VerifyRenderedGlyph(japanese, 'ア');
        VerifyRenderedGlyph(latin, 'A');
        VerifyRenderedGlyph(latin, '−');

        foreach (string path in new[]
        {
            UiRoot + "/prefabs/anim/anim_almanacmenu/AlmanacMenu.controller",
            UiRoot + "/prefabs/anim/anim_almanacplantmenu/AlmanacPlantMenu.controller",
            UiRoot + "/prefabs/anim/anim_almanaczombiemenu/AlmanacZombieMenu.controller",
            UiRoot + "/usefului/slowtrigger/SlowTrigger.controller",
            "Assets/Port41Assets_M10/Resources/particle/anim/Doom.controller",
            "Assets/Resources/particle/anim/doomfire/Doom.controller",
            "Assets/Resources/plants/lilypad/LilyPad.controller",
            "Assets/Port41Assets_W5/Resources/plants/lilypad/LilyPad.controller",
            "Assets/Resources/zombies/zombie/anim/randomplus.controller"
        })
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            Require(controller != null && controller.layers.Length != 0, path + " must contain its authored layers");
            foreach (AnimatorControllerLayer layer in controller.layers) VerifyStateMachine(layer.stateMachine, path);
        }

        foreach (string menu in new[] { "MainMenu", "MainMenuFHD" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiRoot}/mainmenu/{menu}.prefab");
            Require(prefab != null, menu + " must load");
            for (int i = 1; i <= 3; i++)
            {
                var flower = prefab.transform.Find("Btn/Flower" + i);
                Require(flower != null && flower.GetComponent<Graphic>() != null,
                    $"{menu} flower {i} must retain its authored graphic");
                Animator animator = flower.GetComponent<Animator>();
                Require(animator == null || animator.runtimeAnimatorController != null,
                    $"{menu} flower {i} must not contain an unbound Animator");
            }
        }

        Debug.Log($"[E16 FONTS PASS] {labels} UI labels, {fonts.Count} fonts, actual bounded CJK/Latin glyph pages and menu controllers.");
    }

    private static void VerifyAtlasBudget(TMP_FontAsset font)
    {
        Require(font.atlasWidth <= MaxAtlas && font.atlasHeight <= MaxAtlas, font.name + " exceeds the atlas budget");
        foreach (Texture2D page in font.atlasTextures ?? Array.Empty<Texture2D>())
            Require(page == null || (page.width <= MaxAtlas && page.height <= MaxAtlas), font.name + " has an oversized stored page");
    }

    private static void VerifyRenderedGlyph(TMP_FontAsset font, char c)
    {
        Require(font != null && font.material != null, "Expected a real font and material.");
        // TMP requires initialization of the primary page before growing the dynamic atlas.
        Texture2D primary = font.atlasTexture;
        Require(primary != null && font.HasCharacter(c, false, true), font.name + " cannot rasterize " + c);
        Require(font.characterLookupTable.TryGetValue(c, out TMP_Character character) && character.glyph != null,
            font.name + " must register the codepoint in its real atlas");
        int page = character.glyph.atlasIndex;
        Require(page >= 0 && page < font.atlasTextures.Length && font.atlasTextures[page] != null
            && font.atlasTextures[page].width > 0 && font.atlasTextures[page].height > 0,
            font.name + " must pack the glyph into a real texture");
        Require(font.material.GetTexture("_MainTex") == primary, font.name + " material must reference its primary page");
        VerifyAtlasBudget(font);
    }

    private static void VerifyStateMachine(AnimatorStateMachine machine, string path)
    {
        Require(machine != null && (machine.states.Length > 0 || machine.stateMachines.Length > 0), path + " has an empty state machine");
        foreach (ChildAnimatorState child in machine.states)
            Require(child.state != null && child.state.motion != null, path + " has a state without a Motion");
        foreach (ChildAnimatorStateMachine child in machine.stateMachines)
            VerifyStateMachine(child.stateMachine, path);
    }

    private static void Require(bool valid, string description)
    {
        if (!valid) throw new InvalidOperationException("E16 " + description);
    }
}
