using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEngine;

namespace Conbini.Editor
{
    // Kenney Mini Characters, CC0. Runs after FBX import, no commercial store assets.
    public static class OpenCharacterSetup
    {
        const string Source = "Assets/ThirdParty/KenneyMiniCharacters";
        const string Output = "Assets/Settings/OpenCharacters";

        public static void Apply(ConbiniGame game)
        {
            if (!Directory.Exists(Source)) {
                if (Application.isBatchMode) throw new BuildFailedException("CC0 character files missing. Run the workflow asset download step.");
                return;
            }
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            var paths = Directory.GetFiles(Source, "*.fbx", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\','/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            var models = paths.Where(p => {
                var name = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                if (name.Contains("wheelchair") || name.Contains("animation") || name.Contains("accessor")) return false;
                var obj = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                return obj != null && obj.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
            }).ToArray();
            if(models.Length < 2) throw new BuildFailedException("Kenney FBX import yielded fewer than two rigged characters: " + string.Join(", ",paths));
            var selected = models.Take(12).ToArray();
            var prefabs = selected.Select((p,i) => BuildPrefab(p,i)).ToArray();
            game.playerPrefab = prefabs[0];
            game.workerPrefab = prefabs[1];
            game.customerPrefabs = prefabs.Skip(1).ToArray();
            EditorUtility.SetDirty(game);
            Debug.Log("CC0 characters installed: " + string.Join(", ", selected));
        }

        static AnimationClip Choose(AnimationClip[] clips, string keyword)
        {
            return clips.FirstOrDefault(c => c.name.Equals(keyword,StringComparison.OrdinalIgnoreCase))
                ?? clips.FirstOrDefault(c => c.name.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0
                    && c.name.IndexOf("wheelchair",StringComparison.OrdinalIgnoreCase)<0
                    && c.name.IndexOf("carry",StringComparison.OrdinalIgnoreCase)<0
                    && c.name.IndexOf("back",StringComparison.OrdinalIgnoreCase)<0);
        }

        static AnimationClip Loop(AnimationClip source, string path)
        {
            AssetDatabase.DeleteAsset(path);
            var clip=UnityEngine.Object.Instantiate(source);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,path);
            return clip;
        }

        static GameObject BuildPrefab(string path, int index)
        {
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;
            if(importer==null)throw new BuildFailedException("FBX importer missing: "+path);
            if(importer.animationType!=ModelImporterAnimationType.Generic || !importer.importAnimation)
            {
                importer.animationType=ModelImporterAnimationType.Generic;
                importer.importAnimation=true;
                importer.SaveAndReimport();
            }
            var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal)).ToArray();
            var idle=Choose(clips,"idle");
            var walk=Choose(clips,"walk");
            if(idle==null || walk==null)
                throw new BuildFailedException("Idle/Walk not found in "+path+": "+string.Join(", ",clips.Select(c=>c.name)));
            string prefix=Output+"/Actor"+index;
            var idleLoop=Loop(idle,prefix+"_Idle.anim");
            var walkLoop=Loop(walk,prefix+"_Walk.anim");
            AssetDatabase.DeleteAsset(prefix+".controller");
            var controller=AnimatorController.CreateAnimatorControllerAtPath(prefix+".controller");
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var machine=controller.layers[0].stateMachine;
            var idleState=machine.AddState("Idle");idleState.motion=idleLoop;
            var walkState=machine.AddState("Walk");walkState.motion=walkLoop;
            machine.defaultState=idleState;
            var a=idleState.AddTransition(walkState);a.hasExitTime=false;a.duration=.12f;a.AddCondition(AnimatorConditionMode.Greater,.1f,"Speed");
            var b=walkState.AddTransition(idleState);b.hasExitTime=false;b.duration=.12f;b.AddCondition(AnimatorConditionMode.Less,.1f,"Speed");
            var root=new GameObject("Open Actor "+index);
            try {
                var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform,false);
                model.name="Kenney Model";
                var animator=model.GetComponentInChildren<Animator>(true);
                if(animator==null)animator=model.AddComponent<Animator>();
                animator.runtimeAnimatorController=controller;
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var renderers=model.GetComponentsInChildren<Renderer>(true);
                if(renderers.Length==0)throw new BuildFailedException("No renderers: "+path);
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                var palette=Directory.GetFiles(Source,"*.png",SearchOption.AllDirectories)
                    .Select(p=>p.Replace('\\','/')).FirstOrDefault(p=>Path.GetFileName(p).IndexOf("colormap",StringComparison.OrdinalIgnoreCase)>=0);
                var texture=palette==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(palette);
                int matIndex=0;
                foreach(var renderer in renderers){
                    var materials=renderer.sharedMaterials;
                    for(int k=0;k<materials.Length;k++){
                        var old=materials[k];
                        var material=new Material(shader);
                        var tex=old!=null?old.mainTexture:null;
                        material.mainTexture=tex!=null?tex:texture;
                        material.color=tex!=null||texture!=null?Color.white:(old!=null?old.color:Color.white);
                        material.SetFloat("_Smoothness",.18f);
                        string matPath=prefix+"_Mat"+(matIndex++)+".mat";
                        AssetDatabase.DeleteAsset(matPath);AssetDatabase.CreateAsset(material,matPath);
                        materials[k]=material;
                    }
                    renderer.sharedMaterials=materials;
                }
                var bounds=renderers[0].bounds;
                foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                if(bounds.size.y<.001f)throw new BuildFailedException("Invalid model height: "+path);
                float scale=1.18f/bounds.size.y;
                model.transform.localScale*=scale;
                model.transform.localPosition=-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
                string prefabPath=prefix+".prefab";
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
                if(prefab==null)throw new BuildFailedException("Unable to create "+prefabPath);
                Debug.Log("CC0 prefab ready: "+path+" / "+idle.name+" / "+walk.name);
                return prefab;
            } finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
