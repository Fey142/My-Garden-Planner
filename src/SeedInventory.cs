using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization.Json;

namespace Orchard
{
    public sealed class SeedOrigin
    {
        public string Brand, Variety, Packet, Supplier, Person;
        public int? Year;
        internal SeedOrigin Copy(){return (SeedOrigin)MemberwiseClone();}
    }

    public sealed class SeedLot
    {
        public Guid Id=Guid.NewGuid();
        // Transfer is the same packet in another season. Parent is a new generation.
        public Guid? Transfer, Parent;
        public int Season;
        public string Crop, Variety, Brand, Types, Packet, Supplier, Acquired, Expires, Notes;
        public string Unit="packet", State="stock";
        public decimal? Quantity, Germination;
        public int? Year, HarvestYear;
        public bool Home;
        public string ParentPlant;
        public SeedOrigin Origin;
        internal SeedLot Copy(){
            var copy=(SeedLot)MemberwiseClone();
            if(Origin!=null)copy.Origin=Origin.Copy();
            return copy;
        }
    }

    public sealed class SeedPurchase
    {
        public Guid Id=Guid.NewGuid();
        public int Season;
        public string Crop, Variety, Unit="packet", Notes;
        public decimal? Quantity;
        public bool Bought;
    }

    public sealed class SeedInventory
    {
        public List<SeedLot> Lots=new List<SeedLot>();
        public List<SeedPurchase> Shopping=new List<SeedPurchase>();
        public List<Vegetable> Custom=new List<Vegetable>();
        public List<string> Brands=new List<string>();
        internal static readonly string[] Units={"seed","g","packet"};
        internal static readonly string[] States={"stock","reserved","used","expired","missing"};
        internal static readonly string[] Types={"open","F1","organic","treated","pelleted"};
        internal bool HasData {get{return Lots.Count+Shopping.Count+Custom.Count+Brands.Count!=0;}}
        internal SeedInventory Copy(){
            // All edits use an isolated draft. Store only publishes it after a successful disk write.
            var serializer=new DataContractJsonSerializer(typeof(SeedInventory));
            using(var s=new MemoryStream()){
                serializer.WriteObject(s,this);
                s.Position=0;
                return (SeedInventory)serializer.ReadObject(s);
            }
        }
        internal Vegetable Get(string id){
            if(String.IsNullOrEmpty(id))return null;
            Vegetable v;
            return VegetableCatalog.Reference.Entries.TryGetValue(id,out v)?v:Custom.FirstOrDefault(x=>x.Id==id);
        }
        internal string Name(string id){var v=Get(id);return v==null?"":v.FullName;}
        internal bool MatchesCrop(string id,string filter){
            if(filter==null||id==filter)return true;
            var crop=Get(id);
            return crop!=null&&crop.IsSubtype&&crop.Parent==filter;
        }
        internal string Resolve(string parent,string name){
            name=(name??"").Trim();
            if(name=="")return null;
            var catalog=VegetableCatalog.Reference;
            Require(!catalog.Subtypes.Contains(parent));
            var hit=catalog.Search(Custom,parent,name).FirstOrDefault(v=>
                new[]{v.En,v.Sl,v.De}.Concat((v.Aliases??"").Split(';')).Any(s=>String.Equals(s,name,StringComparison.OrdinalIgnoreCase)));
            if(hit!=null)return hit.Id;
            var added=new Vegetable{Id="user-"+Guid.NewGuid().ToString("N"),Parent=parent,En=name,Sl=name,De=name};
            Custom.Add(added);
            return added.Id;
        }
        internal string RememberBrand(string value){
            value=(value??"").Trim();
            if(value=="")return null;
            var known=Brands.FirstOrDefault(b=>String.Equals(b,value,StringComparison.OrdinalIgnoreCase));
            if(known!=null)return known;
            Brands.Add(value);
            return value;
        }
        internal void Link(SeedLot child,SeedLot parent){
            child.Home=true;
            child.Brand=null;
            child.Parent=parent.Id;
            child.Origin=parent.Origin!=null?parent.Origin.Copy():parent.Home?new SeedOrigin():
                new SeedOrigin{Brand=parent.Brand,Variety=Name(parent.Variety),Packet=parent.Packet,
                    Supplier=parent.Supplier,Year=parent.Year??(ValidDate(parent.Acquired)&&!String.IsNullOrEmpty(parent.Acquired)?
                        (int?)Int32.Parse(parent.Acquired.Substring(0,4),CultureInfo.InvariantCulture):null)};
        }
        internal IEnumerable<SeedLot> Filter(int season,string query=null,string crop=null,string variety=null,string brand=null,string state=null){
            return Lots.Where(l=>l.Season==season&&MatchesCrop(l.Crop,crop)&&(variety==null||l.Variety==variety)&&
                (brand==null||l.Brand==brand)&&(state==null||l.State==state)&&
                VegetableCatalog.Matches(query,String.Join(" ",Get(l.Crop).SearchText,
                    Get(l.Variety)==null?"":Get(l.Variety).SearchText,l.Brand,l.Packet,l.Supplier,l.Notes,l.Types,l.ParentPlant,
                    l.Origin==null?"":String.Join(" ",l.Origin.Brand,l.Origin.Packet,l.Origin.Supplier,l.Origin.Person,l.Origin.Variety))));
        }
        internal int Carry(int season){
            var moved=new HashSet<Guid?>(Lots.Select(l=>l.Transfer));
            var pending=Lots.Where(l=>l.Season==season&&!moved.Contains(l.Id)&&(l.State=="stock"||l.State=="reserved")&&
                l.Quantity!=0&&(String.IsNullOrEmpty(l.Expires)||String.CompareOrdinal(l.Expires,(season+1)+"-01-01")>=0)).ToList();
            foreach(var l in pending){
                var next=l.Copy();
                next.Id=Guid.NewGuid();next.Transfer=l.Id;next.Season++;next.State="stock";
                Lots.Add(next);
            }
            return pending.Count;
        }
        internal void Delete(Guid id){
            if(Lots.Any(l=>l.Parent==id||l.Transfer==id))
                throw new InvalidDataException(GardenWorkspace.L("Another lot refers to this lot.","Na to serijo se sklicuje druga serija.","Eine andere Charge verweist auf diese Charge."));
            Lots.RemoveAll(l=>l.Id==id);
        }
        internal SeedPurchase Need(int season,string crop,string variety,string unit,decimal? target){
            // Do not infer seed quantities from plant counts or convert packets into grams.
            var available=Lots.Where(l=>l.Season==season&&MatchesCrop(l.Crop,crop)&&(String.IsNullOrEmpty(variety)||l.Variety==variety)&&
                (l.State=="stock"||l.State=="reserved")).ToList();
            decimal? missing=null;
            if(target.HasValue&&available.All(l=>l.Quantity.HasValue&&l.Unit==unit)){
                missing=target-available.Sum(l=>l.Quantity.Value);
                if(missing<=0)return null;
            }else if(!target.HasValue&&available.Count!=0)return null;
            var existing=Shopping.FirstOrDefault(x=>x.Season==season&&x.Crop==crop&&x.Variety==variety&&x.Unit==unit&&!x.Bought);
            if(existing!=null)return existing;
            var item=new SeedPurchase{Crop=crop,Variety=variety,Season=season,Unit=unit,Quantity=missing};
            Shopping.Add(item);return item;
        }
        static bool ValidDate(string value){
            DateTime d;
            return String.IsNullOrEmpty(value)||DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d);
        }
        static bool ValidYear(int? year){return year==null||year>=1&&year<=9999;}
        static bool Amount(decimal? n,string unit){
            return Units.Contains(unit)&&(!n.HasValue||n>=0&&n<=1000000000m&&(unit!="seed"||n==Decimal.Truncate(n.Value)));
        }
        bool Choice(string crop,string variety){
            var c=Get(crop);var v=Get(variety);
            return c!=null&&c.IsCrop&&(String.IsNullOrEmpty(variety)||
                !VegetableCatalog.Reference.Subtypes.Contains(crop)&&v!=null&&!v.IsCrop&&v.Parent==crop);
        }
        static void Require(bool ok){
            if(!ok)throw new InvalidDataException(GardenWorkspace.L("Check seed data, amounts and origin.",
                "Preveri podatke o semenu, količino in izvor.","Saatgutdaten, Menge und Herkunft prüfen."));
        }
        internal void Validate(){
            Require(Lots!=null&&Shopping!=null&&Custom!=null&&Brands!=null);
            if(!HasData)return;
            var customIds=new HashSet<string>();
            foreach(var v in Custom)Require(v!=null&&v.Id!=null&&v.Id.StartsWith("user-")&&customIds.Add(v.Id)&&
                v.Parent!=null&&!String.IsNullOrWhiteSpace(v.En)&&!String.IsNullOrWhiteSpace(v.Sl)&&!String.IsNullOrWhiteSpace(v.De));
            foreach(var v in Custom)Require(!v.IsSubtype&&(v.Parent==""||Choice(v.Parent,v.Id)));
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var b in Brands)Require(!String.IsNullOrWhiteSpace(b)&&names.Add(b));
            var ids=new HashSet<Guid>();
            foreach(var l in Lots){
                Require(l!=null&&l.Id!=Guid.Empty&&ids.Add(l.Id)&&ValidYear(l.Season)&&ValidYear(l.Year)&&ValidYear(l.HarvestYear)&&
                    Choice(l.Crop,l.Variety)&&Amount(l.Quantity,l.Unit)&&States.Contains(l.State)&&
                    (l.Quantity!=0||l.State!="stock"&&l.State!="reserved")&&(l.State!="used"||l.Quantity==null||l.Quantity==0)&&
                    (l.Germination==null||l.Germination>=0&&l.Germination<=100)&&ValidDate(l.Acquired)&&ValidDate(l.Expires)&&
                    (String.IsNullOrEmpty(l.Types)||l.Types.Split(',').All(t=>Types.Contains(t)))&&
                    (l.Home?String.IsNullOrEmpty(l.Brand):l.Parent==null&&l.Origin==null)&&
                    (l.Origin==null||ValidYear(l.Origin.Year)));
            }
            var lots=Lots.ToDictionary(l=>l.Id);
            var transferred=new HashSet<Guid>();
            foreach(var l in Lots){
                SeedLot p;
                if(l.Transfer.HasValue)
                    Require(lots.TryGetValue(l.Transfer.Value,out p)&&transferred.Add(p.Id)&&
                        l.Season==p.Season+1&&p.Crop==l.Crop&&p.Variety==l.Variety);
                if(l.Parent.HasValue)Require(lots.TryGetValue(l.Parent.Value,out p)&&p.Crop==l.Crop&&p.Season<=l.Season);
            }
            var done=new HashSet<Guid>();
            foreach(var l in Lots){
                var path=new HashSet<Guid>();
                for(var p=l;p.Parent.HasValue&&!done.Contains(p.Id);p=lots[p.Parent.Value])Require(path.Add(p.Id));
                done.UnionWith(path);
            }
            foreach(var x in Shopping)Require(x!=null&&x.Id!=Guid.Empty&&ids.Add(x.Id)&&ValidYear(x.Season)&&
                Choice(x.Crop,x.Variety)&&Amount(x.Quantity,x.Unit));
        }
    }
}
