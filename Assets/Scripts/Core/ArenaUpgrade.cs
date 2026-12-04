using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace Blinkstrike
{
    [DefaultExecutionOrder(-100)]
    public class ArenaUpgrade : MonoBehaviour
    {
        NavMeshDataInstance navigation;
        NavMeshData data;
        void Awake()
        {
            // Enlarge only level geometry. Characters keep their original size.
            var arena = GameObject.Find("Arena");
            var coverRoot = GameObject.Find("Cover");
            var exit = FindAnyObjectByType<ExitZone>();
            if (arena != null) arena.transform.localScale = Vector3.Scale(arena.transform.localScale, new Vector3(1.4f, 1, 1.4f));
            if (coverRoot != null && (arena == null || !coverRoot.transform.IsChildOf(arena.transform)))
            {
                coverRoot.transform.position = Vector3.Scale(coverRoot.transform.position, new Vector3(1.4f, 1, 1.4f));
                coverRoot.transform.localScale = Vector3.Scale(coverRoot.transform.localScale, new Vector3(1.4f, 1, 1.4f));
            }
            if (exit != null && (arena == null || !exit.transform.IsChildOf(arena.transform)))
                exit.transform.position = Vector3.Scale(exit.transform.position, new Vector3(1.4f, 1, 1.4f));
            var goalLight = GameObject.Find("Goal Light");
            if (goalLight != null && (arena == null || !goalLight.transform.IsChildOf(arena.transform)) && (exit == null || !goalLight.transform.IsChildOf(exit.transform)))
                goalLight.transform.position = Vector3.Scale(goalLight.transform.position, new Vector3(1.4f, 1, 1.4f));
            var roster = new List<Grunt>(FindObjectsByType<Grunt>(FindObjectsSortMode.None));
            if (roster.Count > 0)
                while (roster.Count < 8)
                {
                    var extra = Instantiate(roster[0], roster[0].transform.parent);
                    extra.name = "Reinforcement_" + roster.Count;
                    roster.Add(extra);
                }
            var enemies = roster.ToArray();
            System.Array.Sort(enemies, (a,b) => string.CompareOrdinal(a.name,b.name));
            Vector3[] positions =
            {
                new Vector3(-17,0,-3), // Grunt: left approach.
                new Vector3(17,0,-4),  // Grunt: right approach.
                new Vector3(-7,0,3.5f), // Shotgunner: inner left passage.
                new Vector3(-17,2,24), // Sniper: upper platform.
                new Vector3(20,2,25),  // Sniper: upper platform.
                new Vector3(22,0,11),  // Turret: right lane.
                new Vector3(9,0,4),    // Shotgunner: behind central cover.
                new Vector3(-23,0,13)  // Turret: clear of platform front at z=16.8.
            };
            EnemyKind[] kinds = { EnemyKind.Grunt, EnemyKind.Grunt, EnemyKind.Shotgunner, EnemyKind.Sniper, EnemyKind.Sniper, EnemyKind.Turret, EnemyKind.Shotgunner, EnemyKind.Turret };
            for (int i=0;i<enemies.Length;i++)
            {
                enemies[i].Kind = i < kinds.Length ? kinds[i] : EnemyKind.Grunt;
                enemies[i].name = enemies[i].Kind + "_" + (i+1);
                if(i < positions.Length) enemies[i].transform.position = positions[i];
            }
            var cover = GameObject.Find("Cover_West");
            if(cover != null)
            {
                AddCover(cover, "Ambush corner", new Vector3(-23,1.2f,-2),new Vector3(6,2.4f,1));
                AddCover(cover, "East approach",new Vector3(23,1.2f,0),new Vector3(1,2.4f,5));
                AddCover(cover, "Central divider",new Vector3(-5,1.2f,-1),new Vector3(1,2.4f,6));
                foreach (var enemy in enemies)
                {
                    if (enemy.Kind != EnemyKind.Sniper) continue;
                    // Low cover protects the body while leaving the firing position exposed.
                    AddCover(cover, enemy.name + " low cover", enemy.transform.position + new Vector3(0, .4f, -.9f), new Vector3(2.8f, .8f, .5f));
                }
            }
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(new Bounds(Vector3.zero,new Vector3(100,40,100)),~0,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
            sources.RemoveAll(s => s.component != null && (s.component.GetComponentInParent<Grunt>() != null || s.component.GetComponentInParent<PlayerController>() != null || s.component.GetComponentInParent<ExitZone>() != null));
            var settings = NavMesh.GetSettingsByIndex(0);
            data = NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(Vector3.zero,new Vector3(100,40,100)),Vector3.zero,Quaternion.identity);
            if(data != null) navigation = NavMesh.AddNavMeshData(data);
        }
        void AddCover(GameObject template,string label,Vector3 position,Vector3 scale)
        {
            var obj = Instantiate(template,position,Quaternion.identity);
            obj.name = label; obj.transform.localScale = scale;
        }
        void OnDestroy() { navigation.Remove(); if(data != null) Destroy(data); }
    }
}



