"""OdbiĂłr korytarzy etapu 2 w obu kierunkach."""
import sys

from tools.worldgen.wave_corridors import main


if __name__ == "__main__":
    main(["--stages", "2", *sys.argv[1:]])
