# Design notes

Where QuestSharp is meant to go. It records the direction and the ideas; what is implemented is in the
[roadmap](../ROADMAP.md) and the [architecture](../ARCHITECTURE.md).

## The idea

An engine for adventures made of **playable rooms**. It keeps what illustrated adventures have (rooms, descriptions,
inventory, dialogue, scripting) and adds real-time movement, robots, terminals and programs that act on the world.

The loop of the game is: **explore → discover → program → change the world → move on**. The inventory holds objects
and also *executable knowledge*: measurements, documentation, routines.

The engine, the Studio and each game stay separate. CyberQuest is the first game.

## Rooms

- The world is rooms joined by passages (doors, hatches, portals, network links, narrated exits): no continuous
  corridor is needed.
- Every room has an identity, a description, a story told on entry (it may differ between the first and later visits),
  a kind of experience, objects, characters and devices, exits, resources, scripts and persistent state.
- A room is a container with a common contract. The platform room is the first kind; scrolling rooms, text-only rooms
  and other mini-games can follow, each with its own API.

## Input

Every input produces the same game commands (move, jump, examine, search, use, talk, hack, enter): arrow keys, a click
on the scene, a click on a verb, or a typed sentence. Typed commands obey distance and reachability too. This brings
together the Sierra AGI parser, the verbs of the Lucasfilm adventures and action games. The inspirations are
*Impossible Mission* for the rhythm and *Lazy Jones* for the mini-games.

## Hacking

Everything is a computer, so anything can be hacked: a terminal, a thermostat, a microwave oven. Access has a scope,
with explicit permissions and links:

| Scope | Examples |
|---|---|
| Device | microwave, thermostat, terminal, robot |
| Room | lights, doors, sensors, local robots |
| Network or sector | connected devices and rooms |
| Facility | systems shared by the whole adventure |

A device can offer simple commands or open a nested experience (QBSharp console, signal analyser, network map, logic
puzzle, arcade game). Each access declares whether the world outside **continues, slows down or stops**: a protected
terminal leaves time to write a program, an exposed one asks you to run one prepared before.

## Programming and science

- The same problem can be attacked with a number, an expression, a program, or a bot left to do the work.
- The engine judges **the effect obtained in the world**, not whether the player wrote the author's program.
- A program can stay running in a room while the player is elsewhere, and can grow during the whole adventure.
- Part of the puzzle is finding out which problem you are facing: contradicting measurements, instruments to
  calibrate, incomplete documents.
- A possible science adventure built on ScienceSharp: *The Missing Equation*, a research station that still works but
  has lost the models that explain what it is doing. Signals to analyse, drone trajectories, sabotaged sensors,
  constraint systems, simulations compared with the evidence.

## A game is a folder

A game has a general YAML file and scripts, shared resources, and one folder per room with its own resources. YAML
holds structure and configuration, the fluent C# API builds the same model, QBSharp expresses events and behaviour.
Resources to support: images, sprites, MIDI music with an 8-bit character, sound effects, video.

## The Studio and Ralf

The Studio edits the adventure, designs platform rooms, edits YAML and QBSharp, manages resources and previews the
game. Ralf should work through the same Studio operations as the designer (create a room, add a platform or a device,
connect rooms, update a script, import a resource, validate, preview), with validation and undo.
