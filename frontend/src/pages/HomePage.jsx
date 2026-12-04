import { Link } from "react-router";
import Weather from "../components/Weather.jsx";
import ContactForm from "../components/ContactForm.jsx";

export default function HomePage() {
  return <>
    <section className="hero">
      <p className="eyebrow">SOFTWARE ENGINEERING STUDENT</p>
      <h1>Hello, I am<br /><span>Brian Arjun.</span></h1>
      <p className="lead">Projects and notes from my software engineering studies.</p>
      <div className="actions"><Link className="button" to="/projects">Explore my projects →</Link><Link className="button secondary" to="/blogposts">Read my notes</Link></div>
    </section>
    <section className="intro-grid" aria-label="About this portfolio">
      <div><h2>About me</h2></div>
      <div><p>I study HBO-ICT Software Engineering at The Hague University of Applied Sciences.</p><p>I built this portfolio with React, ASP.NET Core and SQL Server.</p></div>
    </section>
    <div className="home-extras"><Weather /><ContactForm /></div>
  </>;
}
