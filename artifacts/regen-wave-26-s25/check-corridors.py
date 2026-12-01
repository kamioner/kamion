"""Odbierz oba kierunki korytarza S8 z wyeksportowanych linków."""
import sys

from tools.worldgen.wave_corridors import main


if __name__ == "__main__":
    main(["--stages", "8", *sys.argv[1:]])
