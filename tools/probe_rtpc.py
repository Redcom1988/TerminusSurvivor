"""Probe how to author an RTPC pitch curve on the Terminus footstep sounds.

Run while the WAAPI server is up on port 8091:
    python tools/probe_rtpc.py
"""

from waapi import WaapiClient

WAAPI_URL = "ws://127.0.0.1:8091/waapi"
ACTOR_ROOT = r"\Actor-Mixer Hierarchy\Default Work Unit\Terminus"


def find_sound(client, path):
    result = client.call("ak.wwise.core.object.get", {
        "from": {"path": [path]},
    }, {"return": ["id", "name", "type", "path"]})
    return result["return"][0] if result.get("return") else None


def main():
    with WaapiClient(url=WAAPI_URL, allow_exception=True) as client:
        param = client.call("ak.wwise.core.object.create", {
            "parent": r"\Game Parameters\Default Work Unit",
            "type": "GameParameter",
            "name": "TerminusScale",
            "onNameConflict": "merge",
        })
        print("PARAM", param)

        sound = find_sound(client, ACTOR_ROOT + r"\Footsteps\lazarus_mvt_footsteps_play")
        print("SOUND", sound)
        if not sound:
            return

        attempts = [
            {"parent": r"\Game Parameters\Default Work Unit", "type": "RTPC", "name": "Pitch"},
            {"parent": param["id"], "type": "RTPC", "name": "Pitch"},
            {"parent": sound["id"], "type": "Modulator", "name": "TerminusScale"},
        ]
        for attempt in attempts:
            try:
                created = client.call("ak.wwise.core.object.create", attempt)
                print("CREATED", attempt["type"], created)
            except Exception as exception:
                print("FAILED", attempt["type"], exception)


main()
