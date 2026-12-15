"""Author a TerminusScale RTPC on the footstep, armor and land sounds.

The curve lowers Pitch as the game parameter rises, so footsteps and landings
sound deeper as Terminus gets bigger. Run with the WAAPI server up on 8091:
    python tools/add_terminus_rtpc.py
"""

from waapi import WaapiClient

WAAPI_URL = "ws://127.0.0.1:8091/waapi"
ACTOR_ROOT = r"\Actor-Mixer Hierarchy\Default Work Unit\Terminus"

# group -> deepest pitch offset in cents at TerminusScale = 100
TARGET_GROUPS = {
    "Footsteps": -600,
    "ArmorHeavy": -600,
    "Land": -700,
    "Jump": -400,
}


def main():
    with WaapiClient(url=WAAPI_URL, allow_exception=True) as client:
        param = client.call("ak.wwise.core.object.create", {
            "parent": r"\Game Parameters\Default Work Unit",
            "type": "GameParameter",
            "name": "TerminusScale",
            "onNameConflict": "merge",
        })
        param_id = param["id"]
        client.call("ak.wwise.core.object.set", {
            "objects": [{"object": param_id, "@Min": 0, "@Max": 100}],
            "onNameConflict": "merge",
        })
        print("PARAM", param_id)

        for group, depth in TARGET_GROUPS.items():
            sounds = client.call("ak.wwise.core.object.get", {
                "from": {"path": [ACTOR_ROOT + "\\" + group]},
                "transform": [{"select": ["children"]}],
            }, {"return": ["id", "name", "type"]})["return"]
            sound_ids = [sound["id"] for sound in sounds]
            if not sound_ids:
                print("NO SOUNDS", group)
                continue
            client.call("ak.wwise.core.object.set", {
                "objects": [
                    {
                        "object": sound_id,
                        "@RTPC": [
                            {
                                "type": "RTPC",
                                "name": "TerminusScale",
                                "Curve": {
                                    "type": "Curve",
                                    "points": [
                                        {"x": 0, "y": 0, "shape": "Linear"},
                                        {"x": 100, "y": depth, "shape": "Linear"},
                                    ],
                                },
                                "notes": "Terminus size pitch",
                                "PropertyName": "Pitch",
                                "ControlInput": param_id,
                            }
                        ],
                    }
                    for sound_id in sound_ids
                ],
            })
            print("RTPC", group, len(sound_ids), depth)

        client.call("ak.wwise.core.project.save", {})
        print("SAVED")


main()
