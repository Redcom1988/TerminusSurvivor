"""Add OathDistort pitch RTPC to Siphon channel sounds for Undying Oath."""
from waapi import WaapiClient

WAAPI_URL = "ws://127.0.0.1:8080/waapi"
ACTOR_ROOT = r"\Actor-Mixer Hierarchy\Default Work Unit\Terminus"
TARGET_GROUPS = ["SiphonActivate", "SiphonLoop", "SiphonEnd"]
PITCH_CENTS = -700


def main():
    with WaapiClient(url=WAAPI_URL, allow_exception=True) as client:
        param = client.call("ak.wwise.core.object.create", {
            "parent": r"\Game Parameters\Default Work Unit",
            "type": "GameParameter",
            "name": "OathDistort",
            "onNameConflict": "merge",
        })
        param_id = param["id"]
        client.call("ak.wwise.core.object.set", {
            "objects": [{"object": param_id, "@Min": 0, "@Max": 100}],
            "onNameConflict": "merge",
        })
        print("PARAM", param_id)

        for group in TARGET_GROUPS:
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
                                "name": "OathDistort",
                                "Curve": {
                                    "type": "Curve",
                                    "points": [
                                        {"x": 0, "y": 0, "shape": "Linear"},
                                        {"x": 100, "y": PITCH_CENTS, "shape": "Linear"},
                                    ],
                                },
                                "notes": "Undying Oath channel pitch",
                                "PropertyName": "Pitch",
                                "ControlInput": param_id,
                            }
                        ],
                    }
                    for sound_id in sound_ids
                ],
            })
            print("RTPC", group, sound_ids)

        client.call("ak.wwise.core.project.save", {})
        print("SAVED")


main()
