// Phase 1 asset import setup: Humanoid rigs, clip names/loops/root bake, character material textures.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class SNAssetSetup
{
    const string Root = "Assets/SpiralNightmares";
    static readonly HashSet<string> Loops = new HashSet<string> {
        "Idle", "Walk", "Run", "Crouch_Idle", "Crouch_Walk", "Sneak_Walk", "Falling_Idle", "Climb_Ladder",
        "Hanging_Idle_Ledge", "Push", "Pull", "Carry_Idle", "Carry_Move", "Bow_Aim_Idle", "Glide_Hang" };

    [MenuItem("Spiral Nightmares/Phase1/Setup Imported Assets")]
    public static void Run()
    {
        var log = new StringBuilder();
        // Characters -> Humanoid, create avatar
        foreach (var c in new[] { "Timmy_Archer", "Kaya_Tinkerer" })
        {
            var p = Root + "/Models/Characters/" + c + ".fbx";
            var imp = (ModelImporter)AssetImporter.GetAtPath(p);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.SaveAndReimport();
        }
        var timmyAvatar = AssetDatabase.LoadAllAssetsAtPath(Root + "/Models/Characters/Timmy_Archer.fbx").OfType<Avatar>().FirstOrDefault();
        var kayaAvatar = AssetDatabase.LoadAllAssetsAtPath(Root + "/Models/Characters/Kaya_Tinkerer.fbx").OfType<Avatar>().FirstOrDefault();
        log.AppendLine("Timmy avatar: " + (timmyAvatar ? (timmyAvatar.isValid ? "valid" : "INVALID") + (timmyAvatar.isHuman ? " human" : " nonhuman") : "missing"));
        log.AppendLine("Kaya avatar: " + (kayaAvatar ? (kayaAvatar.isValid ? "valid" : "INVALID") + (kayaAvatar.isHuman ? " human" : " nonhuman") : "missing"));

        // Animations -> Humanoid, copy Timmy avatar, names, loops, root baked into pose
        foreach (var p in Directory.GetFiles(Root + "/Animations", "*.fbx").OrderBy(x => x))
        {
            var name = Path.GetFileNameWithoutExtension(p);
            var imp = (ModelImporter)AssetImporter.GetAtPath(p.Replace('\\', '/'));
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = kayaAvatar;
            var clips = imp.defaultClipAnimations;
            if (clips.Length == 0) clips = imp.clipAnimations;
            foreach (var c in clips)
            {
                c.name = name;
                c.loopTime = Loops.Contains(name);
                c.lockRootRotation = true;
                c.keepOriginalOrientation = false;
                c.lockRootHeightY = true;
                c.keepOriginalPositionY = true;
                c.heightFromFeet = false;
                c.lockRootPositionXZ = true;
                c.keepOriginalPositionXZ = false;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            var ac = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview"));
            var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault();
            log.AppendLine(name + " | clip=" + (ac ? ac.name + " " + ac.length.ToString("F2") + "s" + (ac.humanMotion ? " human" : " generic") + (ac.isLooping ? " loop" : "") : "none")
                + " | avatar=" + (av ? (av.isValid ? "valid" : "INVALID") : "none") + " | avgSpeed=" + (ac ? ac.averageSpeed.ToString("F2") : ""));
        }

        // Character textures -> URP Lit base map / normal
        AssignCharTextures("Timmy_Archer", "Timmy_Archer.fbm/Ch09_1001_Diffuse.png", "Timmy_Archer.fbm/Ch09_1001_Normal.png", log);
        AssignCharTextures("Kaya_Tinkerer", "Kaya_Tinkerer.fbm/OccupyGuy_diffuse.jpg", "Kaya_Tinkerer.fbm/OccupyGuy_normal.jpg", log);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("/workspace/spiral-nightmares/_phase1/logs");
        File.WriteAllText("/workspace/spiral-nightmares/_phase1/logs/asset_setup.txt", log.ToString());
        Debug.Log("[SNAssetSetup]\n" + log);
    }

    static void AssignCharTextures(string ch, string diffuse, string normal, StringBuilder log)
    {
        var p = Root + "/Models/Characters/" + ch + ".fbx";
        var dir = Root + "/Models/Characters/";
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + diffuse);
        var nrmPath = dir + normal;
        var nImp = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
        if (nImp != null && nImp.textureType != TextureImporterType.NormalMap) { nImp.textureType = TextureImporterType.NormalMap; nImp.SaveAndReimport(); }
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>())
        {
            if (diff) { m.SetTexture("_BaseMap", diff); m.SetTexture("_MainTex", diff); }
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            log.AppendLine(ch + " material " + m.name + " base=" + (m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "none") + " normal=" + (m.GetTexture("_BumpMap") ? m.GetTexture("_BumpMap").name : "none"));
        }
    }
}
