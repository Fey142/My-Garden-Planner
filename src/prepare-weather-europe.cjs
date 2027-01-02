// node src/prepare-weather-europe.cjs ne_10m_admin_0_countries.geojson
// Natural Earth 1:10m Admin 0 Countries, public domain.
// https://naturalearthdata.com/downloads/10m-cultural-vectors/10m-admin-0-countries/
const fs=require("fs"),zlib=require("zlib"),path=require("path");
const rows=[];
for(const f of JSON.parse(fs.readFileSync(process.argv[2],"utf8")).features){
    const code=f.properties.ADM0_A3;
    if(f.properties.CONTINENT!=="Europe" && !["CYP","CYN","CNM","ESB","WSB","TUR","KAZ"].includes(code))continue;
    for(const polygon of f.geometry.type==="Polygon"?[f.geometry.coordinates]:f.geometry.coordinates){
        const ring=polygon[0];
        if(!ring.some(([lon,lat])=>lon>=-32 && lon<=70 && lat>=34 && lat<=82))continue;
        if(code==="TUR" && !ring.every(([lon])=>lon<29.2))continue; // Thrace
        if(code==="ESP" && ring.every(([,lat])=>lat<36))continue;
        // Limit the two large Eurasian polygons to a rough Ural corridor.
        const points=ring.map(([lon,lat])=>[Math.round(10000*Math.min(72,lon< -90?lon+360:lon)),Math.round(10000*lat)]);
        const flat=points.flat();
        rows.push([code,...flat].join(" "));
    }
}
fs.writeFileSync(path.join(__dirname,"WeatherEurope.txt.gz"),zlib.gzipSync(rows.join("\n"),{level:9}));