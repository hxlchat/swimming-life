using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Conbini.Editor
{
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Conbini.unity";
        [MenuItem("Conbini/Initialize or Open Store")]
        public static void Initialize()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Settings");
            AssetDatabase.Refresh();
            const string rendererPath="Assets/Settings/ConbiniRenderer.asset";
            const string pipelinePath="Assets/Settings/ConbiniURP.asset";
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if(!renderer){
                renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer,rendererPath);
            }
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if(!pipeline){
                pipeline=UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR=false;
                pipeline.renderScale=1;
                pipeline.shadowDistance=35;
                AssetDatabase.CreateAsset(pipeline,pipelinePath);
            }
            pipeline.msaaSampleCount=4;
            pipeline.shadowDistance=25;
            GraphicsSettings.defaultRenderPipeline=pipeline;
            QualitySettings.renderPipeline=pipeline;
            QualitySettings.vSyncCount=0;
            PlayerSettings.productName="Conbini Rush";
            PlayerSettings.companyName="Conbini";
            const string materialPath="Assets/Settings/RuntimeLitReference.mat";
            if(!AssetDatabase.LoadAssetAtPath<Material>(materialPath)){
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if(shader)AssetDatabase.CreateAsset(new Material(shader),materialPath);
            }
            var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!File.Exists(ScenePath)){
                if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Conbini Game");
                var game=root.AddComponent<ConbiniGame>();
                game.runtimeMaterialReference=mat;
                EditorSceneManager.SaveScene(scene,ScenePath);
            }else if(EditorSceneManager.GetActiveScene().path!=ScenePath){
                if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            var activeGame=UnityEngine.Object.FindFirstObjectByType<ConbiniGame>();
            if(activeGame==null)throw new UnityEditor.Build.BuildFailedException("Conbini Game missing from scene.");
            OpenCharacterSetup.Apply(activeGame);
            StoreArtSetup.Apply(activeGame);
            EditorSceneManager.MarkSceneDirty(activeGame.gameObject.scene);
            EditorSceneManager.SaveScene(activeGame.gameObject.scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("Conbini scene ready. Enter Play mode. For mobile input accept the Input System activation prompt or set Active Input Handling to Input System Package (New) / Both.");
        }

        [MenuItem("Conbini/Run Economy Smoke Tests")]
        public static void EconomySmokeTests()
        {
            void Check(bool ok,string message){if(!ok)throw new System.Exception("Conbini test failed: "+message);}
            var s=new StoreState();
            Check(s.Valid&&s.cap==5&&s.money==0,"initial state");
            for(int i=0;i<5;i++)Check(s.Pick(0,s.bag,s.cap),"pick milk");
            Check(!s.Pick(0,s.bag,s.cap),"capacity");
            Check(!s.Pick(1,s.bag,20),"locked ice cream");
            for(int i=0;i<5;i++)Check(s.Restock(0,s.bag),"restock");
            Check(s.stock[0]==5&&StoreState.Total(s.bag)==0,"inventory balances");
            Check(s.Take(0),"customer takes product");
            s.Sell(0);Check(s.money==12&&s.sold==1,"sale amount");
            Check(!s.Buy(0),"unaffordable upgrade");
            s.money=1000;Check(s.Buy(0)&&s.cap==8&&s.money==950,"capacity upgrade");
            Check(s.Buy(2)&&s.worker&&s.money==850,"worker purchase");
            Check(s.Buy(3)&&s.expand&&s.money==700,"unlock ice cream");
            Check(s.Pick(1,s.bag,s.cap)&&s.Restock(1,s.bag)&&s.Take(1),"ice cream cycle");
            s.Sell(1);Check(s.money==720&&s.sold==2,"ice cream price");
            Check(JsonUtility.FromJson<StoreState>(JsonUtility.ToJson(s)).Valid,"JSON round trip");
            Debug.Log("Conbini economy smoke tests passed.");
        }
    }
}
