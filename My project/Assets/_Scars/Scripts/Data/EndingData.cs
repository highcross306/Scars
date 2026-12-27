using System.Collections.Generic;
using Scars.Core;
using UnityEngine;

namespace Scars.Data
{
    [CreateAssetMenu(menuName = "Scars/Ending")]
    public class EndingData : DataAsset
    {
        [SerializeField] string title;
        public string Title { get => title; internal set => title = value; }
        [SerializeField] [TextArea] string[] epilogue = new string[0];
        public IReadOnlyList<string> Epilogue { get => epilogue; internal set => epilogue = DataCopy.ToArray(value); }
    }
}
