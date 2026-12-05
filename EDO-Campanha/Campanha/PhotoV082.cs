using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

public partial class Campaign {
    // Only real product artwork: no booster-wrapper substitutes for boxes.
    static string SetKey(string name){var k=Key(name);if(k.StartsWith("THELEGENDOFBLUEEYES"))k=k[3..];if(k=="MAGICRULER"||k=="SPELLRULER")return "SPELLRULER";return k;}
    static string DeckKey(string name){var k=SetKey(name).Replace("YUGIOH","").Replace("TCG","").Replace("ENGLISH","").Replace("STRUCTUREDECK","").Replace("STARTERDECK","");return k;}
    static string PackKey(string name)=>Regex.Replace(SetKey(name),@"^DUELISTPACK[0-9]+(?=[A-Z])","DUELISTPACK");
    static bool MatchGroup(Product pr,string group,bool deck){
        if(SetKey(pr.Name)==SetKey(group)||PackKey(pr.Name)==PackKey(group))return true;
        if(deck){string a=DeckKey(pr.Name),b=DeckKey(group);if(pr.Code.Equals("5DS1",StringComparison.OrdinalIgnoreCase)&&a=="5DS")a="5DS2008";return a.Length>2&&a==b;}
        return false;
    }
    async Task<List<string>> SealedUrls(Product pr,bool box){var output=new List<string>();
        groupTask??=FetchSealed("groups");JsonDocument groups;try{groups=await groupTask;}catch{groupTask=null;return output;}
        var candidates=groups.RootElement.GetProperty("results").EnumerateArray().Where(e=>MatchGroup(pr,Str(e,"name"),!box)).Take(5).ToArray();
        foreach(var group in candidates){if(!group.TryGetProperty("groupId",out var gid)||!gid.TryGetInt32(out int id))continue;
            if(!productTasks.TryGetValue(id,out var task))productTasks[id]=task=FetchSealed(id+"/products");JsonDocument doc;try{doc=await task;}catch{productTasks.Remove(id);continue;}
            var choices=doc.RootElement.GetProperty("results").EnumerateArray().Select(e=>(Name:Str(e,"name"),Url:Str(e,"imageUrl"),Id:e.TryGetProperty("productId",out var pid)&&pid.TryGetInt32(out int pi)?pi:0))
            .Where(x=>!Regex.IsMatch(x.Name,@"special edition|\bcase\b|\blot\b|empty|display case|reprint|anniversary|\b2[- ]pack\b|\bset of\b|no box|without box|deck only|\bplayset\b",RegexOptions.IgnoreCase))
            .Where(x=>{string n=SetKey(x.Name);if(box)return (n.Contains("BOOSTERBOX")||n.Contains("BOOSTERDISPLAY")||n=="BOX"||n=="BOOSTERBOX");if(Regex.IsMatch(x.Name,@"booster|display|\bbox\b|\btin\b|\bbundle\b",RegexOptions.IgnoreCase))return false;return n.Contains("STARTERDECK")||n.Contains("STRUCTUREDECK")||n==SetKey(pr.Name)||DeckKey(x.Name)==DeckKey(pr.Name);})
            .OrderBy(x=>x.Name.Contains("1st Edition",StringComparison.OrdinalIgnoreCase)?0:1).ThenBy(x=>x.Name.Length);
            foreach(var choice in choices){if(choice.Url!="")output.Add(choice.Url);if(choice.Id>0)output.Add($"https://product-images.tcgplayer.com/fit-in/437x437/{choice.Id}.jpg");}
        }return output.Distinct().ToList();
    }
    readonly Dictionary<string,DateTime> missingPhotos=new(StringComparer.OrdinalIgnoreCase);
    Dictionary<string,string[]>? photoSources;
    Dictionary<string,string[]> PhotoSources(){if(photoSources!=null)return photoSources;try{return photoSources=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(Path.Combine(ShopRoot,"imagens-produtos","fontes-v082.json")))??new();}catch{return new();}}
    static Image? LocalPhoto(string path){try{if(!File.Exists(path))return null;using var img=Image.FromFile(path);if(img.Width<100||img.Height<100)return null;return new Bitmap(img);}catch{return null;}}
    static bool SafePhotoUri(string? address,out Uri uri){return Uri.TryCreate(address,UriKind.Absolute,out uri!)&&uri.Scheme=="https"&&!uri.IsLoopback&&uri.HostNameType==UriHostNameType.Dns&&uri.UserInfo=="";}
    async Task<Image?> DownloadPhoto(string? address,string path){try{if(!SafePhotoUri(address,out var uri))return null;
        using var req=new HttpRequestMessage(HttpMethod.Get,uri);req.Headers.TryAddWithoutValidation("User-Agent","EDOCampanha/0.8.2 (product artwork)");req.Headers.TryAddWithoutValidation("Accept","image/jpeg,image/png,image/*;q=0.8");
        using var res=await sealedHttp.SendAsync(req,HttpCompletionOption.ResponseHeadersRead);if(!res.IsSuccessStatusCode||res.Content.Headers.ContentLength>12_000_000)return null;
        using var ms=new MemoryStream();using var input=await res.Content.ReadAsStreamAsync();using var cancel=new CancellationTokenSource(TimeSpan.FromSeconds(15));byte[] buffer=new byte[32768];int read;while((read=await input.ReadAsync(buffer.AsMemory(),cancel.Token))>0){if(ms.Length+read>12_000_000)return null;ms.Write(buffer,0,read);}ms.Position=0;
        using var image=Image.FromStream(ms,true,true);if(image.Width<100||image.Height<100||image.Width>12000||image.Height>12000)return null;
        double scale=Math.Min(1,800.0/Math.Max(image.Width,image.Height));var result=new Bitmap(image,Math.Max(1,(int)(image.Width*scale)),Math.Max(1,(int)(image.Height*scale)));try{result.Save(path,ImageFormat.Jpeg);}catch{}return result;
        }catch{return null;}}
    static string Attr(string tag,string name){var m=Regex.Match(tag,@"(?:^|\s)"+Regex.Escape(name)+@"\s*=\s*(['"" ])(?<v>.*?)\1",RegexOptions.IgnoreCase|RegexOptions.Singleline);return m.Success?WebUtility.HtmlDecode(m.Groups["v"].Value):"";}
    static string AbsolutePhoto(string page,string url){try{return new Uri(new Uri(page),url).AbsoluteUri;}catch{return "";}}
    async Task<string?> PageCover(string page){try{if(!SafePhotoUri(page,out var uri))return null;string html=await sealedHttp.GetStringAsync(uri);foreach(Match m in Regex.Matches(html,@"<meta\b[^>]*>",RegexOptions.IgnoreCase)){string p=Attr(m.Value,"property");if(p=="og:image"||p=="og:image:secure_url"){string u=Attr(m.Value,"content");if(u!=""&&!Regex.IsMatch(u,@"logo|default|placeholder|noimage",RegexOptions.IgnoreCase))return AbsolutePhoto(page,u);}}return null;}catch{return null;}}
    // Match issue number, not release date (some promo release dates differ from the cover date).
    readonly Dictionary<int,Task<string>> magazineLists=new();
    async Task<string?> MagazineCover(HistoricalProduct h){try{var m=Regex.Match(h.Id,@"^shonen-jump-vol-(\d+)-issue-(\d+)-promotional-card$");if(!m.Success)return null;int vol=int.Parse(m.Groups[1].Value),issue=int.Parse(m.Groups[2].Value),num=(vol-1)*12+issue;int year=2002+vol;
        string page=$"https://www.mycomicshop.com/search?tid=441821&minyr={year}&maxyr={year}";if(!magazineLists.TryGetValue(year,out var task))magazineLists[year]=task=sealedHttp.GetStringAsync(page);string html;try{html=await task;}catch{magazineLists.Remove(year);return null;}
        foreach(Match tag in Regex.Matches(html,@"<img\b[^>]*>",RegexOptions.IgnoreCase)){string alt=Attr(tag.Value,"alt")+" "+Attr(tag.Value,"title");if(!Regex.IsMatch(alt,@"(?:Issue\s*#\s*|Shonen Jump[^#]*#\s*)"+num+@"(?!\d)",RegexOptions.IgnoreCase))continue;string src=Attr(tag.Value,"data-src");if(src=="")src=Attr(tag.Value,"src");if(src!=""&&!Regex.IsMatch(src,@"logo|default|placeholder|noimage|nocover|blank",RegexOptions.IgnoreCase))return AbsolutePhoto(page,src);}
        return null;}catch{return null;}}
    // Wiki gallery fallback: only explicitly labelled box/display files for booster boxes.
    async Task<List<string>> WikiProductPhotos(Product pr,bool box){var result=new List<string>();try{
        string title=pr.Name.Replace(" (TCG)","");string api="https://yugipedia.com/api.php?action=query&format=json&redirects=1&prop=images&imlimit=max&titles="+Uri.EscapeDataString(title);
        using var d=JsonDocument.Parse(await sealedHttp.GetStringAsync(api));var files=d.RootElement.GetProperty("query").GetProperty("pages").EnumerateObject().SelectMany(p=>p.Value.TryGetProperty("images",out var images)?images.EnumerateArray().Select(x=>Str(x,"title")).ToArray():Array.Empty<string>()).Where(x=>x!="").ToArray();
        string code=Key(pr.Code);var selected=files.Where(x=>Key(x).Contains(code)&&Regex.IsMatch(x,box?@"box|display":@"deck|packaging|box",RegexOptions.IgnoreCase)&&!Regex.IsMatch(x,@"OCG|[-_]JP|[-_]KR|[-_]CN|[-_]DE|[-_]FR|[-_]IT|[-_]SP|[-_]PT|logo|cardback|case|specialedition|anniversary",RegexOptions.IgnoreCase)).OrderByDescending(x=>Regex.IsMatch(x,@"EN|TCG",RegexOptions.IgnoreCase)).Take(4).ToArray();
        if(selected.Length==0)return result;string info="https://yugipedia.com/api.php?action=query&format=json&prop=imageinfo&iiprop=url&iiurlwidth=600&titles="+Uri.EscapeDataString(string.Join("|",selected));using var dd=JsonDocument.Parse(await sealedHttp.GetStringAsync(info));foreach(var p in dd.RootElement.GetProperty("query").GetProperty("pages").EnumerateObject()){if(!p.Value.TryGetProperty("imageinfo",out var list))continue;foreach(var a in list.EnumerateArray()){string u=Str(a,"thumburl");if(u=="")u=Str(a,"url");if(u!="")result.Add(u);}}
        }catch{}return result;}
    async Task<Image?> LoadProductArt(PackOption option){if(option.Product is not Product pr){return option.Category is >=0 and <=3?LocalPhoto(Path.Combine(ShopRoot,"imagens-produtos","campanha-"+option.Category+".jpg")):null;}bool promo=option.Category==7,box=option.Category==6,deck=option.Category==5;string code=promo?option.Rule!.HistoricalId:pr.Code+(box?"-BOX":"");
        if(string.IsNullOrWhiteSpace(code)||code.IndexOfAny(Path.GetInvalidFileNameChars())>=0||code.Contains(".."))return null;
        string folder=Path.Combine(ShopRoot,"imagens-produtos");foreach(var ext in new[]{".jpg",".jpeg",".png",".bmp",".gif"}){var local=LocalPhoto(Path.Combine(folder,code+ext));if(local!=null)return local;}
        // Keep the original booster art route, which already works on the player's PC.
        if(option.Category==4){var booster=await CachedImage("produtos",pr.Code+pr.Name,pr.Image);if(booster!=null)return booster;}
        await imageGate.WaitAsync();try{
            string dir=Path.Combine(Home,"imagens","fotos-reais-v082");Directory.CreateDirectory(dir);string path=Path.Combine(dir,code+".jpg");var cached=LocalPhoto(path);if(cached!=null)return cached;
            // Do not keep stale failed downloads forever; also allow manual local images immediately.
            if(missingPhotos.TryGetValue(code,out var fail)&&DateTime.UtcNow-fail<TimeSpan.FromMinutes(3))return null;
            var sources=PhotoSources();var urls=new List<string>();if(sources.TryGetValue(code,out var specific))urls.AddRange(specific);if(promo&&!Historical(option).Expansion&&pr.Code!="JUMP"&&pr.Code!="JMP"&&sources.TryGetValue(pr.Code,out var byCode))urls.AddRange(byCode);
            if(!promo){try{var original=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(folder,"fontes.json")));if(original!=null&&original.TryGetValue(code,out var old))urls.Add(old);}catch{}}
            else {var h=Historical(option);if(h.Image!="")urls.Add(h.Image);}
            foreach(string u in urls.Distinct()){string? address=u.StartsWith("page:",StringComparison.Ordinal)?await PageCover(u[5..]):u;var art=await DownloadPhoto(address,path);if(art!=null)return art;}
            if(promo){var h=Historical(option);var address=await MagazineCover(h);var art=await DownloadPhoto(address,path);if(art!=null)return art;}
            if(box||deck){foreach(var u in await SealedUrls(pr,box)){var art=await DownloadPhoto(u,path);if(art!=null)return art;}foreach(var u in await WikiProductPhotos(pr,box)){var art=await DownloadPhoto(u,path);if(art!=null)return art;}}
            if(deck||option.Category==4){var art=await DownloadPhoto(pr.Image,path);if(art!=null)return art;}
            missingPhotos[code]=DateTime.UtcNow;return null;
        }catch{return null;}finally{imageGate.Release();}}
}
