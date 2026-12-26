using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class RaidGunSetup
{
    const string Kit = "Assets/BigRookGames/_AssetPacks/Stylized Weapon Pack/M4 Scoped Assault Rifle/";
    const string ControllerPath = "Assets/Raid/Operator.controller";

    static T Load<T>(string relative) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(Kit + relative);
        if (!asset) throw new System.InvalidOperationException("Missing M4 asset " + relative);
        return asset;
    }

    static Transform Node(Transform parent, string name, Vector3 point)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = point;
        return t;
    }

    public static RaidGun Attach(GameObject hero)
    {
        var anim = hero.GetComponent<Animator>();
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller)
        {
            string original = anim.runtimeAnimatorController
                ? AssetDatabase.GetAssetPath(anim.runtimeAnimatorController)
                : "Assets/StarterAssets/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";
            if (!AssetDatabase.CopyAsset(original, ControllerPath))
                throw new System.InvalidOperationException("Unable to copy player controller from " + original);
            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        }
        var layers = controller.layers;
        layers[0].iKPass = true;
        controller.layers = layers;
        EditorUtility.SetDirty(controller);
        anim.runtimeAnimatorController = controller;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var gun = hero.AddComponent<RaidGun>();
        gun.rifle = Node(hero.transform, "M4 • shoulder rig", new Vector3(.17f, 1.43f, .045f));
        var fbx = Object.Instantiate(Load<GameObject>("Models/Assault_Rifle_M4_with_scope.fbx"), gun.rifle, false);
        // The kit points along -X. Locate the stock's butt on our origin and scale to 0.91 m.
        var model = fbx.transform;
        model.localRotation = Quaternion.Euler(0,90,0);
        model.localScale = Vector3.one * .237f;
        model.localPosition = new Vector3(0,-.0943f,.29f);
        var extra = fbx.GetComponent<Animator>();
        if(extra) Object.DestroyImmediate(extra);
        var bounds = fbx.GetComponentsInChildren<Renderer>();
        foreach (var r in bounds)
            Debug.Log("M4 mesh " + r.name + " " + r.bounds);
        gun.muzzle = Node(gun.rifle, "Muzzle", Vector3.forward * .917f);
        gun.lightBurst = gun.muzzle.gameObject.AddComponent<Light>();
        gun.lightBurst.range = 3.3f;
        gun.lightBurst.color = new Color(1,.49f,.12f);
        gun.lightBurst.intensity = 0;
        gun.source = gun.rifle.gameObject.AddComponent<AudioSource>();
        gun.source.playOnAwake = false;
        gun.shot = Load<AudioClip>("Audio/SFX_Assault Single Shot.wav");
        gun.equip = Load<AudioClip>("Audio/SFX_Equip Assault Rifle.wav");
        const string path = "Assets/Raid/Incandescent.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat,path);
        }
        gun.tracer = Node(hero.transform, "Tracer", Vector3.zero).gameObject.AddComponent<LineRenderer>();
        gun.tracer.sharedMaterial = mat;
        gun.tracer.useWorldSpace = true;
        gun.tracer.positionCount = 2;
        gun.tracer.enabled = false;
        gun.tracer.startWidth = .012f;
        gun.tracer.endWidth = .026f;
        gun.tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        gun.tracer.receiveShadows = false;
        gun.tracer.startColor = new Color(1,.56f,.12f,.28f);
        gun.tracer.endColor = new Color(1,.91f,.57f,.89f);
        gun.sparks = Node(hero.transform,"Hot brass",Vector3.zero).gameObject.AddComponent<ParticleSystem>();
        gun.sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = gun.sparks.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 180;
        main.gravityModifier = .8f;
        var emission = gun.sparks.emission;
        emission.enabled = false;
        var shape = gun.sparks.shape;
        shape.enabled = false;
        var particles = gun.sparks.GetComponent<ParticleSystemRenderer>();
        particles.sharedMaterial = mat;
        particles.renderMode = ParticleSystemRenderMode.Stretch;
        particles.velocityScale = .022f;
        particles.lengthScale = 1.8f;
        return gun;
    }
}
