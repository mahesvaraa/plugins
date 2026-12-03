"""
Category: Data Processing
Tags: demo, file-io
This is a sample script to demonstrate the ScriptHub functionality.
It prints a message and lists files in the current directory.
"""

import os
import time

print("Hello from the sample script!")
print(f"Current working directory: {os.getcwd()}")

# Simulate some work
for i in range(5):
    print(f"Processing item {i+1}...")
    time.sleep(0.5)

print("Listing files:")
for f in os.listdir("."):
    print(f" - {f}")

print("Done!")
