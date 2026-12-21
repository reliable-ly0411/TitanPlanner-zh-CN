#!/usr/bin/env python3
"""Keep the development entry point separate and require desktop acceptance."""
from promote import DEVELOPMENT, promote


def main():
    promote(DEVELOPMENT)


if __name__ == '__main__':
    main()
