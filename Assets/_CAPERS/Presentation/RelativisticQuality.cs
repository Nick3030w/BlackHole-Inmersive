using UnityEngine;

namespace Capers.Presentation
{
    [CreateAssetMenu(menuName="CAPERS/Calidad relativista")]
    public sealed class RelativisticQuality : ScriptableObject
    {
        [System.Serializable]
        public struct Profile
        {
            public string name;
            [Range(.2f,1)] public float scale;
            [Range(96,760)] public int steps;
            [Range(.015f,.18f)] public float radialStep;
            public bool fourthOrder;
            [Range(0,3)] public float skyMip;
            public Profile(string n,float s,int k,float h,bool rk,float mip)
            { name=n;scale=s;steps=k;radialStep=h;fourthOrder=rk;skyMip=mip; }
        }

        [SerializeField] private Profile[] profiles = {
            new Profile("Performance",.30f,320,.115f,false,.9f),
            new Profile("Balanced",.43f,450,.098f,true,.65f),
            new Profile("Cinematic",.60f,560,.072f,true,.4f),
            new Profile("Research",.75f,740,.052f,true,.35f)
        };
        public int Count => profiles.Length;
        public Profile Get(int index) => profiles[Mathf.Clamp(index,0,profiles.Length-1)];
    }
}
