# NutriPlate AR | Augmented reality meal-building game

NutriPlate AR is an educational augmented reality game designed to make learning about Filipino food groups more interactive. Players scan a printed Game Mat with an Android device, place 3D food models on the AR plate and solve three missions using food-group knowledge.

**Tools** · Unity 6000.5.9f1 · C# · Vuforia Engine 11.4.4 · Android · GLB 3D models

## How it works

The game uses Vuforia image target tracking to anchor virtual foods to the Game Mat. Players drag items from a shared inventory, review mission objectives, and receive feedback and points for completing challenges. Mission progress is preserved when the tracking target temporarily leaves the camera view.

| Mission | Gameplay |
| --- | --- |
| The Meal Planner | Identify food groups and assemble a virtual meal using the inventory. |
| The Meal Detective | Identify a missing food group using the clues provided. |
| Filipino Recipe Builder | Recreate a Filipino-inspired recipe using ingredients and a fictional in-game coin budget. |

The game focuses on general food-group recognition and variety, not personalized dietary recommendations, calorie tracking or real-world food prices.

## Game Mat

[Download the printable NutriPlate AR Game Mat (PDF)](downloads/NutriPlate-AR-Game-Mat.pdf)

The printed mat is the image target used by the original Android build.

## Project source

This repository contains the C# game scripts, selected editor utilities, Unity project settings and package version information. It is a source showcase, not a complete build-ready Unity project.

Generated Unity folders, third-party raw models, sample assets, the Vuforia SDK archive and license configuration are excluded. The original project used the locally supplied Vuforia 11.4.4 package; rebuilding requires the corresponding SDK, an appropriate license, the original scene and assets or properly licensed replacements.

[Third-party model credits](ASSET_CREDITS.md)

## Project preview

<a href="https://bongalosjeru.github.io/screenshots/nutriplate-ar-1.webp"><img src="https://bongalosjeru.github.io/screenshots/nutriplate-ar-1.webp" width="31%" alt="Main menu"></a>
<a href="https://bongalosjeru.github.io/screenshots/nutriplate-ar-2.webp"><img src="https://bongalosjeru.github.io/screenshots/nutriplate-ar-2.webp" width="31%" alt="Meal Planner — inventory"></a>
<a href="https://bongalosjeru.github.io/screenshots/nutriplate-ar-3.webp"><img src="https://bongalosjeru.github.io/screenshots/nutriplate-ar-3.webp" width="31%" alt="Meal Planner — food-group classification"></a>

<a href="https://bongalosjeru.github.io/screenshots/nutriplate-ar-4.webp"><img src="https://bongalosjeru.github.io/screenshots/nutriplate-ar-4.webp" width="31%" alt="Meal Detective"></a>
<a href="https://bongalosjeru.github.io/screenshots/nutriplate-ar-5.webp"><img src="https://bongalosjeru.github.io/screenshots/nutriplate-ar-5.webp" width="31%" alt="Filipino Recipe Builder"></a>
<a href="https://bongalosjeru.github.io/screenshots/nutriplate-ar-6.webp"><img src="https://bongalosjeru.github.io/screenshots/nutriplate-ar-6.webp" width="31%" alt="Mission results"></a>

[Main menu](screenshots/nutriplate-ar-1.webp) · [Meal Planner — inventory](screenshots/nutriplate-ar-2.webp) · [Meal Planner — food-group classification](screenshots/nutriplate-ar-3.webp) · [Meal Detective](screenshots/nutriplate-ar-4.webp) · [Filipino Recipe Builder](screenshots/nutriplate-ar-5.webp) · [Mission results](screenshots/nutriplate-ar-6.webp)

[Jeru Bongalos’s portfolio](https://bongalosjeru.github.io/)
