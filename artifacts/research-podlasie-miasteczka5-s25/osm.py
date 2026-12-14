import osmium,json,pathlib
p=pathlib.Path(__file__).parent
rows=[]
for o in osmium.FileProcessor('Data/raw/osm/podlaskie-261108.osm.pbf').with_locations().with_filter(osmium.filter.KeyFilter('maxweight','maxheight','hgv','place','amenity','highway','landuse','industrial','craft','building','shop','railway','man_made')):
 if o.is_relation():continue
 n=o if o.is_node() else o.nodes[0]
 if 22.95<n.lon<23.42 and 53.41<n.lat<53.71:
  t=dict(o.tags)
  if t.get('place') and t.get('name') in ['Suchowola','Dąbrowa Białostocka','Janów','Korycin','Sztabin']:print(n.lon,n.lat,t["name"])
  rows.append([o.type_str()+str(o.id),t,[(n.lon,n.lat)] if o.is_node() else [(v.lon,v.lat) for v in o.nodes]])
(p/'osm.json').write_text(json.dumps(rows))

