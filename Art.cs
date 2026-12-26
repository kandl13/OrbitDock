using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Globalization;

partial class Crew {
    // Updates are marshalled back to the WinForms thread by await.
    bool artEnabled = true;
    const int ArtLimit = 192;
    readonly Dictionary<string, Bitmap> artwork = new Dictionary<string, Bitmap>();
    bool artBusy, artAgain, artDisposed;
    volatile int artGeneration;
    class ArtBatch { public ArtItem[] data {get;set;} }
    class ArtItem {
        public long targetId {get;set;}
        public string state {get;set;}
        public string imageUrl {get;set;}
    }
    static byte[] artBytes(Uri uri,int limit) {
        var req=(HttpWebRequest)WebRequest.Create(uri);
        req.AllowAutoRedirect=false;
        req.UseDefaultCredentials=false;
        req.CookieContainer=null;
        req.Timeout=5000; req.ReadWriteTimeout=5000;
        req.UserAgent="OrbitDock/4.0";
        using(var response=(HttpWebResponse)req.GetResponse()) {
            if(response.StatusCode!=HttpStatusCode.OK || response.ContentLength>limit)return null;
            using(var input=response.GetResponseStream())
            using(var output=new MemoryStream()){
                byte[] buf=new byte[8192];int n;
                while((n=input.Read(buf,0,buf.Length))>0){
                    if(output.Length+n>limit)return null;
                    output.Write(buf,0,n);
                }
                return output.ToArray();
            }
        }
    }
    static ArtItem[] artTargets(string kind,string[] keys){
        try{
            if(ServicePointManager.SecurityProtocol!=0)ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string route=kind=="u"?"users/avatar-headshot?userIds=":"places/gameicons?placeIds=";
            var uri=new Uri("https://thumbnails.roblox.com/v1/"+route+String.Join(",",keys.Select(k=>k.Substring(1)))+"&size=150x150&format=Png&isCircular=false");
            byte[] json=artBytes(uri,128*1024);
            if(json!=null){
                var batch=new JavaScriptSerializer().Deserialize<ArtBatch>(Encoding.UTF8.GetString(json));
                if(batch!=null && batch.data!=null)return batch.data;
            }
        }catch(Exception){}
        return new ArtItem[0];
    }
    static Bitmap artBitmap(string url){
        try{
            Uri uri;
            if(!Uri.TryCreate(url,UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!=""||
               !uri.Host.EndsWith(".rbxcdn.com",StringComparison.OrdinalIgnoreCase))return null;
            byte[] b=artBytes(uri,512*1024);
            // Decode only expected 150 x 150 PNGs.
            if(b==null || b.Length<33 || b[0]!=137 || b[1]!=80 || b[2]!=78 || b[3]!=71 ||
               b[16]!=0||b[17]!=0||b[18]!=0||b[19]!=150||b[20]!=0||b[21]!=0||b[22]!=0||b[23]!=150)return null;
            using(var stream=new MemoryStream(b))
            using(var image=Image.FromStream(stream,false,true))
                if(image.Width==150 && image.Height==150)return new Bitmap(image);
        }catch(Exception){}
        return null;
    }
    void clearArtwork(){
        foreach(var b in artwork.Values)b.Dispose();
        artwork.Clear();
    }
    void artRepaint(){
        if(coverPanel!=null&&!coverPanel.IsDisposed)coverPanel.Invalidate(true);
        if(roster!=null&&!roster.IsDisposed)roster.Invalidate();
        if(library!=null&&!library.IsDisposed)library.Invalidate();
    }
    void repaintBadge4(string key){
        if(coverPanel!=null&&!coverPanel.IsDisposed)coverPanel.Invalidate(true);
        var list=key[0]=='u'?roster:library;
        if(list.IsDisposed||list.Items.Count==0||!list.IsHandleCreated)return;
        for(int i=Math.Max(0,list.TopIndex);i<list.Items.Count;i++){
            var area=list.GetItemRectangle(i);if(area.Top>=list.Height)break;
            if(list==roster){
                if("u"+((Account)list.Items[i]).UserId!=key)continue;
            }else{
                var entry=(Entry)list.Items[i];
                if(invite(entry.Url)||"g"+place(entry.Url)!=key)continue;
            }
            list.Invalidate(area);
        }
    }
    async void requestArt(){
        if(testing||artDisposed||IsDisposed)return;
        if(!artEnabled){artGeneration++;artAgain=false;clearArtwork();artRepaint();return;}
        if(!IsHandleCreated)return;
        if(artBusy){artAgain=true;return;}
        artBusy=true;
        int gen=artGeneration;
        try{
            var ids=accounts.Select(x=>x.UserId).Where(x=>validId(x)).Select(x=>"u"+x)
                .Concat(catalog.Select(shareable).Where(x=>x!=null).Select(x=>"g"+place(x)))
                .Where(k=>k.Skip(1).All(c=>c>='0'&&c<='9')).Distinct().Take(ArtLimit).ToArray();
            foreach(var old in artwork.Keys.Except(ids).ToArray()){artwork[old].Dispose();artwork.Remove(old);}
            artRepaint();
            foreach(string kind in new[]{"u","g"}){
                var pending=ids.Where(k=>k.StartsWith(kind,StringComparison.Ordinal)&&!artwork.ContainsKey(k)).ToArray();
                for(int i=0;i<pending.Length;i+=25){
                    if(gen!=artGeneration||artDisposed||IsDisposed)return;
                    var keys=pending.Skip(i).Take(25).ToArray();
                    var results=await Task.Run(()=>artTargets(kind,keys));
                    foreach(var item in results){
                        if(gen!=artGeneration||artDisposed||IsDisposed)return;
                        if(item==null||item.state!="Completed")continue;
                        string key=kind+item.targetId.ToString(CultureInfo.InvariantCulture);
                        if(!keys.Contains(key)||artwork.ContainsKey(key))continue;
                        var bitmap=await Task.Run(()=>artBitmap(item.imageUrl));
                        if(bitmap==null)continue;
                        if(gen!=artGeneration||artDisposed||IsDisposed){bitmap.Dispose();return;}
                        artwork.Add(key,bitmap);
                        repaintBadge4(key);
                    }
                }
            }
        }catch(Exception){}finally{
            artBusy=false;
            if(artAgain&&!artDisposed&&!IsDisposed){artAgain=false;requestArt();}
        }
    }
    bool drawArt(Graphics g, Rectangle badge, string key){
        Bitmap img;
        if(!artEnabled||String.IsNullOrEmpty(key)||!artwork.TryGetValue(key,out img)||badge.Width<=0||badge.Height<=0)return false;
        var state=g.Save();
        try{
            using(var path=key[0]=='u'?new GraphicsPath():badgeBox(badge.X,badge.Y,badge.Width,badge.Height,badge.Width*.23f)){
                if(key[0]=='u')path.AddEllipse(badge);
                g.SetClip(path,CombineMode.Intersect);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(img,badge);
            }
            return true;
        }finally{g.Restore(state);}
    }
    void disposeArt(){artDisposed=true;artGeneration++;clearArtwork();}
}


