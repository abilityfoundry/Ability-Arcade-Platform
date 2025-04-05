# Xogo VR

**Empowering Accessible Play. Building Inclusive Realities.**

Xogo VR is an open-source immersive VR/AR platform designed to empower users with limited mobility. Our goal is to create virtual environments that are not only intuitive and engaging but also fully accessible with just one or two buttons.

Developed by **Ability Foundry**, Xogo VR brings cutting-edge interaction design to the service of inclusivity, enabling users with physical challenges to navigate, play, and express themselves within virtual spaces.

## 🎯 Project Vision

> _"Everyone deserves access to meaningful play, creativity, and exploration — regardless of physical ability."_  
> Xogo VR aims to redefine interaction in XR by removing traditional barriers. The system is built from the ground up with adaptive input, gaze-based interaction, simplified navigation, and highly modular game systems.

## 🕹️ Included Games

Xogo VR currently includes four game experiences, each designed to be intuitive, therapeutic, and fun:

### 🌸 Cloudy Garden
Use clouds and rain to help flowers bloom across a magical garden. Designed to encourage calm focus, this game supports gentle interaction and gradual challenge progression.

### 🎵 Music Café
A musical rhythm game where users tap along to visual notes. Combines timing, audio feedback, and colorful animations for an engaging multisensory experience.

### 🧪 Monster Mash
Mix colored slimes to create your own custom monsters. Explore combinations, experiment with creativity, and meet your creation come to life.

### 🏃‍♀️ Endless Runner (working title)
A fast-paced reaction game where users dodge obstacles and collect points. Designed with accessibility-first input switching and lane navigation.

## 💡 Key Features

- ✅ **One/Two-Button Interaction**: Compatible with assistive switches and simplified controllers.
- 🌐 **Gaze-Based Navigation**: Optional eye/head-tracking support for hands-free interaction.
- 🎮 **Modular Game Management**: Plug-and-play architecture for adding new experiences.
- 🎨 **Customizable UI/UX**: Adaptive layout system for different accessibility needs.
- ☁️ **Cloud Sync Support**: Firebase-based profile and data persistence system.
- 📡 **WebRTC Streaming & TCP Control**: Enables remote control, input mirroring, and real-time assistance.


## 🔧 Requirements

- Unity 2022.3 LTS (URP)
- XR Interaction Toolkit
- Firebase SDK for Unity
- Unity WebRTC Package

> Note: This project is designed for standalone VR headsets (tested on Meta Quest 3), with support for USB/BT adaptive input devices.

## 🚀 Getting Started

Clone the repo:

```bash
gh repo clone abilityfoundry/VR-Rehabilitation
```

Open the project in Unity and load the `MainScene` to begin development or testing.
### 🔐 Android Keystore

This project does **not** include a keystore file.

To build for Android, you'll need to generate your own keystore:

```bash
keytool -genkey -v -keystore your-key.keystore -alias your-alias \
-keyalg RSA -keysize 2048 -validity 10000
## 🤝 Contributing

We believe inclusive technology should be open and collaborative. If you have ideas, improvements, or accessibility expertise to share — we’d love to hear from you.

Please see our [CONTRIBUTING.md](CONTRIBUTING.md) (coming soon) for guidelines.

## 🛡️ License

Xogo VR is released under the **MIT License**.  
We encourage adaptation and customization — especially by educators, clinicians, and accessibility advocates.

## 🙌 Acknowledgments

- Designed in collaboration with occupational therapists, educators, and assistive tech users.
- Special thanks to the open-source community and accessibility pioneers whose work inspires this project.

---

**Ability Foundry**  
> Building technology for a more inclusive future.
