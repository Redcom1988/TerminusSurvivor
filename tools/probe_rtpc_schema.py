"""Introspect the Wwise 2023.1 RTPC schema from the live project.

Run with the WAAPI server up on 8091:
    python tools/probe_rtpc_schema.py
"""

from waapi import WaapiClient

WAAPI_URL = "ws://127.0.0.1:8091/waapi"
SOUND_PATH = r"\Actor-Mixer Hierarchy\Default Work Unit\Terminus\Footsteps\lazarus_mvt_footsteps_play"


def main():
    with WaapiClient(url=WAAPI_URL, allow_exception=True) as client:
        found = client.call("ak.wwise.core.object.get", {
            "from": {"path": [SOUND_PATH]},
        }, {"return": ["id", "name", "type", "classId"]})["return"][0]
        print("SOUND", found)
        class_id = found["classId"]

        names = client.call("ak.wwise.core.object.getPropertyAndReferenceNames",
                            {"classId": class_id})
        flat = names if isinstance(names, list) else names.get("return", names)
        print("NAMES", flat)

        for prop in ("Pitch", "RTPC", "PitchModulator"):
            try:
                info = client.call("ak.wwise.core.object.getPropertyInfo",
                                   {"classId": class_id, "property": prop})
                print("INFO", prop, info)
            except Exception as exception:
                print("INFO_FAILED", prop, type(exception).__name__)


main()
