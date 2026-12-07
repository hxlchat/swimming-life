using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Conbini.Editor
{
    // Import CC0 assets as ordinary Unity prefab references. No runtime downloads.
    public static class StoreArtSetup
    {
        const string Out="Assets/Settings/StoreArt";
        static string[] Models(string pack) => Directory.GetFiles("Assets/ThirdParty/"+pack,"*.fbx",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).OrderBy(p=>p).ToArray();
        static string Name(string p)=>Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
        static string Pick(string[] paths,params string[] names) {
            foreach(var n in names) { var p=paths.FirstOrDefault(x=>Name(x)==n); if(p!=null)return p; }
            return null;
        }
        static Texture2D Palette(string path) {
            var dir=Path.GetDirectoryName(path);
            for(int i=0;i<3&&dir!=null;i++,dir=Path.GetDirectoryName(dir)) {
                var p=Directory.GetFiles(dir,"*.png",SearchOption.AllDirectories).FirstOrDefault(x=>Name(x)=="colormap");
                if(p!=null)return AssetDatabase.LoadAssetAtPath<Texture2D>(p.Replace('\\','/'));
            }
            return null;
        }
        static GameObject Model(string id,string path,Vector3 dimensions,bool centered=false,bool emptyShelf=false,string isolate=null)
        {
            if(path==null)throw new BuildFailedException("Missing CC0 model for "+id);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(source==null)throw new BuildFailedException("Cannot import "+path);
            var root=new GameObject(id);
            try {
                var model=UnityEngine.Object.Instantiate(source,root.transform,false);
                if(isolate!=null){
                    var part=model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t!=model.transform&&t.name.ToLowerInvariant().StartsWith(isolate));
                    if(part==null)throw new BuildFailedException("Missing product mesh "+isolate+" in "+path);
                    var isolated=UnityEngine.Object.Instantiate(part.gameObject,root.transform,false);
                    UnityEngine.Object.DestroyImmediate(model);model=isolated;model.SetActive(true);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
                }
                if(emptyShelf) {
                    foreach(var child in model.GetComponentsInChildren<Transform>(true).Where(t=>t!=model.transform && new[]{"carton","box","product","item","bottle","bag"}.Any(k=>t.name.ToLowerInvariant().StartsWith(k))).ToArray())
                        if(child!=null) child.gameObject.SetActive(false);
                }
                var rs=model.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                if(rs.Length==0)throw new BuildFailedException("No geometry for "+id);
                var bounds=rs[0].bounds; foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);
                var sz=bounds.size;
                if(sz.x<.0001f||sz.z<.0001f)throw new BuildFailedException("Invalid bounds "+id);
                Vector3 scale=new(dimensions.x/sz.x,sz.y>.0001f?dimensions.y/sz.y:1,dimensions.z/sz.z);
                model.transform.localScale=Vector3.Scale(model.transform.localScale,scale);
                model.transform.localPosition=-Vector3.Scale(new Vector3(bounds.center.x,centered?bounds.center.y:bounds.min.y,bounds.center.z),scale);
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                var tex=Palette(path);
                int n=0;
                foreach(var renderer in rs) {
                    var arr=renderer.sharedMaterials;
                    for(int i=0;i<arr.Length;i++) {
                        var old=arr[i];var mat=new Material(shader);
                        var oldTex=old!=null?old.mainTexture:null;
                        mat.mainTexture=oldTex!=null?oldTex:tex;
                        mat.color=mat.mainTexture!=null?Color.white:(old!=null?old.color:Color.white);
                        mat.SetFloat("_Smoothness",.19f);
                        string m=Out+"/"+id+"_mat"+(n++)+".mat";
                        AssetDatabase.DeleteAsset(m);AssetDatabase.CreateAsset(mat,m);arr[i]=mat;
                    }
                    renderer.sharedMaterials=arr;
                }
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,Out+"/"+id+".prefab");
                if(prefab==null)throw new BuildFailedException("Prefab save failed "+id);
                Debug.Log("StoreArt "+id+" => "+path);
                return prefab;
            } finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        static Texture2D UI(string[] paths,string color,string kind) {
            var p=paths.FirstOrDefault(x=>x.ToLowerInvariant().Contains("/"+color+"/")&&Name(x).Contains(kind)&&!Name(x).Contains("pressed")&&!Name(x).Contains("outline"))
                ?? paths.FirstOrDefault(x=>Name(x).Contains(kind)&&x.ToLowerInvariant().Contains(color));
            return p==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static AudioClip Audio(string[] paths,params string[] keys) {
            foreach(var k in keys) { var p=paths.FirstOrDefault(x=>Name(x).Contains(k));if(p!=null){var c=AssetDatabase.LoadAssetAtPath<AudioClip>(p);if(c!=null)return c;} }
            return paths.Select(p=>AssetDatabase.LoadAssetAtPath<AudioClip>(p)).FirstOrDefault(c=>c!=null);
        }
        public static void Apply(ConbiniGame game) {
            if(!Directory.Exists("Assets/ThirdParty/KenneyShop")) {
                if(Application.isBatchMode)throw new BuildFailedException("CC0 shop assets missing.");
                return;
            }
            Directory.CreateDirectory(Out);AssetDatabase.Refresh();
            var shop=Models("KenneyShop");var food=Models("KenneyFood");
            game.shelfPrefab=Model("Shelf",Pick(shop,"shelf-empty","shelf","shelf-boxes"),new(1.85f,1.62f,.8f),false,true);
            game.freezerPrefab=Model("Freezer",Pick(shop,"freezer","freezers-standing","freezer-standing"),new(1.85f,.88f,.8f));
            game.registerPrefab=Model("Checkout",Pick(shop,"cash-register","checkout","cash-register-counter"),new(1.17f,1.54f,1.49f));
            game.wallPrefab=Model("Wall",Pick(shop,"wall"),new(1.10f,1.14f,.18f));
            game.floorPrefab=Model("Floor",Pick(shop,"floor"),new(1,.045f,1));
            game.basketPrefab=Model("Basket",Pick(shop,"shopping-basket","basket"),new(.38f,.30f,.32f));
            game.cartPrefab=Model("Cart",Pick(shop,"shopping-cart","cart","hand-truck"),new(.54f,.74f,.72f));
            var milk=Pick(food,"milk","milk-carton","carton","drink-carton")??food.FirstOrDefault(x=>Name(x).Contains("milk")||Name(x).Contains("carton"));
            var ice=Pick(food,"ice-cream-cup","ice-cream","ice-cream-tub","ice-cream-cone")??food.FirstOrDefault(x=>Name(x).Contains("ice-cream"));
            game.milkPrefab=milk!=null?Model("Milk",milk,new(.24f,.35f,.23f),true):Model("Milk",Pick(shop,"shelf-boxes"),new(.24f,.35f,.23f),true,false,"carton");
            game.iceCreamPrefab=Model("IceCream",ice,new(.27f,.28f,.25f),true);
            var ui=Directory.GetFiles("Assets/ThirdParty/KenneyUI","*.png",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).Where(p=>!p.ToLowerInvariant().Contains("spritesheet")).OrderBy(p=>p).ToArray();
            game.uiGreen=UI(ui,"green","button");game.uiGray=UI(ui,"grey","button")??UI(ui,"gray","button")??UI(ui,"blue","button");
            if(game.uiGreen==null||game.uiGray==null)throw new BuildFailedException("UI buttons missing in CC0 pack");
            var sounds=Directory.GetFiles("Assets/ThirdParty/KenneyAudio","*",SearchOption.AllDirectories).Where(p=>p.EndsWith(".ogg")||p.EndsWith(".wav")).Select(p=>p.Replace('\\','/')).OrderBy(p=>p).ToArray();
            game.pickSound=Audio(sounds,"click","tap");game.stockSound=Audio(sounds,"switch","snap");game.saleSound=Audio(sounds,"confirmation","confirm","positive");game.upgradeSound=Audio(sounds,"maximize","confirmation","confirm");
            if(game.pickSound==null||game.saleSound==null)throw new BuildFailedException("CC0 sound clips missing");
            EditorUtility.SetDirty(game);
            Debug.Log("Store art prefab and audio assignments complete.");
        }
    }
}
