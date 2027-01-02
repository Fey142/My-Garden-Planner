using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Media.Imaging;

namespace Orchard
{
    internal static class VegetableArtwork
    {
        static readonly Dictionary<string,BitmapSource> images=new Dictionary<string,BitmapSource>();
        static readonly object gate=new object();

        internal static string RootId(string id)
        {
            if(String.IsNullOrEmpty(id))return null;
            var entries=VegetableCatalog.Reference.Entries;
            Vegetable v;
            if(!entries.TryGetValue(id,out v))return null;
            // Catalogue validates each parent chain. Custom entries retain their neutral icon.
            while(!String.IsNullOrEmpty(v.Parent)){
                if(!entries.TryGetValue(v.Parent,out v))return null;
            }
            return v.Id;
        }
        static BitmapSource Read(string id,string prefix,string suffix)
        {
            string root=RootId(id);if(root==null)return null;
            string name=prefix+root+suffix;
            lock(gate){
                BitmapSource cached;
                if(images.TryGetValue(name,out cached))return cached;
                using(Stream stream=AssetResources.Open(name)){
                    if(stream==null)return null;
                    var frame=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    frame.Freeze();images.Add(name,frame);return frame;
                }
            }
        }
        internal static BitmapSource Photo(string id){return Read(id,"Vegetable.Photo.",".jpg");}
        internal static BitmapSource Icon(string id){return Read(id,"Vegetable.Icon.",".png");}
    }
}
