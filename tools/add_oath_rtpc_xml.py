import pathlib, re, uuid, random

root = pathlib.Path(r'C:\Personal\projects\TerminusSurvivor')
wwu = root / 'TerminusSurvivorWWISE' / 'Actor-Mixer Hierarchy' / 'Default Work Unit.wwu'
gp = root / 'TerminusSurvivorWWISE' / 'Game Parameters' / 'Default Work Unit.wwu'

def guid():
    return '{' + str(uuid.uuid4()).upper() + '}'

def short_id():
    return str(random.randint(100000000, 999999999))

gp_id = guid()
audio = wwu.read_text(encoding='utf-8')
if 'OathDistort' in audio:
    raise SystemExit('OathDistort already present')

# Add game parameter
gpt = gp.read_text(encoding='utf-8')
param_xml = f'''\t\t\t\t<GameParameter Name="OathDistort" ID="{gp_id}">
\t\t\t\t\t<PropertyList>
\t\t\t\t\t\t<Property Name="InitialValue" Type="Real64" Value="0"/>
\t\t\t\t\t\t<Property Name="Max" Type="Real64" Value="100"/>
\t\t\t\t\t</PropertyList>
\t\t\t\t</GameParameter>
'''
if gpt.count('</ChildrenList>') < 1:
    raise SystemExit('Game params ChildrenList not found')
gpt = gpt.replace('</ChildrenList>', param_xml + '\t\t\t</ChildrenList>', 1)
gp.write_text(gpt, encoding='utf-8')

def rtpc_block():
    return f'''\t\t\t\t\t\t\t\t\t<ObjectLists>
\t\t\t\t\t\t\t\t\t\t<ObjectList Name="RTPC">
\t\t\t\t\t\t\t\t\t\t\t<Reference>
\t\t\t\t\t\t\t\t\t\t\t\t<Local>
\t\t\t\t\t\t\t\t\t\t\t\t\t<RTPC Name="" ID="{guid()}" ShortID="{short_id()}">
\t\t\t\t\t\t\t\t\t\t\t\t\t\t<PropertyList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Property Name="PropertyName" Type="string" Value="Pitch"/>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t</PropertyList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t<ReferenceList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Reference Name="ControlInput">
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<ObjectRef Name="OathDistort" ID="{gp_id}" WorkUnitID="{{84877B46-88FB-4043-A98B-FA57370DC9EC}}"/>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</Reference>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Reference Name="Curve">
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Custom>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Curve Name="" ID="{guid()}">
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<PropertyList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Property Name="Flags" Type="int32" Value="65537"/>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</PropertyList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<PointList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Point>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<XPos>0</XPos>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<YPos>0</YPos>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Flags>5</Flags>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</Point>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Point>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<XPos>100</XPos>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<YPos>-700</YPos>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t<Flags>37</Flags>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</Point>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</PointList>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</Curve>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</Custom>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t</Reference>
\t\t\t\t\t\t\t\t\t\t\t\t\t\t</ReferenceList>
\t\t\t\t\t\t\t\t\t\t\t\t\t</RTPC>
\t\t\t\t\t\t\t\t\t\t\t\t</Local>
\t\t\t\t\t\t\t\t\t\t\t</Reference>
\t\t\t\t\t\t\t\t\t\t</ObjectList>
\t\t\t\t\t\t\t\t\t</ObjectLists>
'''

for sound in ('lazarus_sp_powersiphon_activate_play',
              'lazarus_sp_powersiphon_loop_play',
              'lazarus_sp_powersiphon_end_play'):
    idx = audio.find(f'<Sound Name="{sound}"')
    if idx < 0:
        raise SystemExit('sound not found ' + sound)
    # find end of the sound's ChildrenList (first one after sound start)
    close = audio.find('</ChildrenList>', idx)
    if close < 0:
        raise SystemExit('ChildrenList close not found for ' + sound)
    insert_at = close + len('</ChildrenList>')
    audio = audio[:insert_at] + '\n' + rtpc_block() + audio[insert_at:]
    print('RTPC added to', sound)

wwu.write_text(audio, encoding='utf-8')
print('Wwise project XML updated')
