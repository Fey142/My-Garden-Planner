// node src/prepare-map-guide.cjs ne_10m_admin_0_countries.geojson
// Natural Earth 1:10m Admin 0 Countries (public domain).
// Extract only shared land edges: a coastline is not a country border.
const fs = require("node:fs"), zlib = require("node:zlib"), path = require("node:path");
const countries = JSON.parse(fs.readFileSync(process.argv[2], "utf8")).features;
const names = ["en", "sl", "de"].map(lang => new Intl.DisplayNames(lang, {type:"region"}));
const output = [], edges = new Map(), land = new Set();
const point = p => p[0]+","+p[1];
function edge(a,b) { return a<b ? a+" "+b : b+" "+a; }
function rings(f) {
    return f.geometry.type==="Polygon" ? f.geometry.coordinates : f.geometry.coordinates.flat();
}
for (const f of countries) {
    const p=f.properties, code=p.ISO_A2_EH;
    if (/^[A-Z]{2}$/.test(code) && Math.abs(p.LABEL_Y)<85 && p.LABEL_X!=null && p.LABEL_Y!=null) {
        const labels=names.map(n=>n.of(code));
        output.push([Math.ceil(p.MIN_LABEL),p.LABEL_X,p.LABEL_Y,...labels].join("\t"));
    }
    for (const ring of rings(f)) {
        let a=point(ring[0]);
        for (const next of ring.slice(1)) {
            const b=point(next), k=edge(a,b);
            const other=edges.get(k);
            if (other && other!==p.ADM0_A3 && other!=="SVN" && p.ADM0_A3!=="SVN") land.add(k);
            else edges.set(k,p.ADM0_A3);
            a=b;
        }
    }
}
// The app uses its finer geoBoundaries outline for Slovenia instead.
for (const f of countries) {
    for (const ring of rings(f)) {
        let line=[], a=point(ring[0]);
        function flush() { if (line.length>1) output.push(line.join(" ")); line=[]; }
        for (const next of ring.slice(1)) {
            const b=point(next);
            if (land.delete(edge(a,b))) {
                if (!line.length) line.push(a);
                line.push(b);
            } else flush();
            a=b;
        }
        flush();
    }
}
fs.writeFileSync(path.join(__dirname,"MapGuide.txt.gz"),zlib.gzipSync(output.join("\n"),{level:9}));
console.log(output.filter(x=>x.includes("\t")).length+" country labels, "+output.filter(x=>!x.includes("\t")).length+" shared paths");
